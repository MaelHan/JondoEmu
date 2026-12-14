using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Protocol.Game.Wire;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Microsoft.Data.Sqlite;
using Xunit;
using Wire = Jondo.Unity.Protocol.Game.Wire.Messages;

namespace Jondo.Unity.Tests.Economy;

/// <summary>
/// Two actual loopback GameSessions dispatch native lrm messages to the same
/// atomic marketplace. Uses only newly created accounts in isolated QA SQLite.
/// </summary>
[Collection("forgemagic")]
public sealed class BakNativeInGameEconomyTests
{
    private const long SellerAccount = 8_900_012_901, BuyerAccount = 8_900_012_902;
    private const int Server = 1;
    private static readonly long Map = 191105026;
    private const int UnitRate = 500;

    private static byte[] Packet(int action, long ogrines, int rate)
    {
        long kamas = checked(ogrines * rate);
        var request = new Wire.lrm
        {
            Gcuc = kamas,
            Gcud = (Wire.lqz)action,
            Gcue = rate,
            Gcuf = ogrines,
        };
        return new Wire.hea
        {
            Fllm = new Wire.hdy
            {
                Fllg = new Any
                {
                    TypeUrl = "type.ankama.com/lrm",
                    Value = ByteString.CopyFrom(request.ToByteArray())
                },
                Fllh = -1
            }
        }.ToByteArray();
    }

    private static long NewCharacter(long account, string name, long kamas)
    {
        int head = HeadTable.DefaultHeadId(11, 0);
        long charId = DatabaseManager.CreateCharacter(account, Server, name,
            11, 0, head, [-1, -1, -1, -1, -1],
            Map, 50, 0, 0, Array.Empty<(int, int)>());
        Assert.True(charId > 0);
        using var db = new SqliteConnection(DatabaseManager.WorldConnectionString);
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = """
            UPDATE Characters SET Kamas=$amount
            WHERE Id=$id AND AccountId=$account AND ServerId=$server;
            """;
        cmd.Parameters.AddWithValue("$amount", kamas);
        cmd.Parameters.AddWithValue("$id", charId);
        cmd.Parameters.AddWithValue("$account", account);
        cmd.Parameters.AddWithValue("$server", Server);
        Assert.Equal(1, cmd.ExecuteNonQuery());
        return charId;
    }

    private static void GiveTradeableOgrines(long account, long amount)
    {
        // This method is deliberately test-only. It runs under a fresh QA root;
        // real game users must get their Ogrines from the shop or an exchange.
        _ = BakExchangeStore.Live.Rates(Server);
        using var db = new SqliteConnection(DatabaseManager.WorldConnectionString);
        db.Open();
        using var tx = db.BeginTransaction();
        BakOgrineLedger.Credit(db, tx, account, amount,
            DateTimeOffset.UtcNow.ToUnixTimeSeconds(), linked: false);
        tx.Commit();
    }

    private static async Task DispatchNative(ClientPipe pipe, int action, long ogrines, int rate = UnitRate)
    {
        using var context = SessionContext.Push(pipe.Session);
        var result = await GameNodeProxy.DispatchPacketAsync(pipe.Session,
            Packet(action, ogrines, rate),
            new GameEntryService(pipe.Session, new GameEntryBackend()),
            () => throw new InvalidOperationException("Native BaK must never use legacy fallback."));
        Assert.Equal(GameEntryResult.Handled, result);
    }

    [Fact]
    public async Task Game_socket_ogrine_listing_and_two_account_purchase_move_exact_balances()
    {
        long seller = NewCharacter(SellerAccount, "Bak-Seller-Socket", 800_000);
        long buyer = NewCharacter(BuyerAccount, "Bak-Buyer-Socket", 1_000_000);
        try
        {
            GiveTradeableOgrines(SellerAccount, 1000);
            await using var sellerPipe = await ClientPipe.OpenAsync(
                SellerAccount, seller, Map, "Bak-Seller-Socket");
            await using var buyerPipe = await ClientPipe.OpenAsync(
                BuyerAccount, buyer, Map, "Bak-Buyer-Socket");
            sellerPipe.Session.State.Kamas = 800_000;
            buyerPipe.Session.State.Kamas = 1_000_000;

            // Action 4: a native Ogrine sell offer is fully escrowed.
            await DispatchNative(sellerPipe, action: 4, ogrines: 1000);
            var offer = Assert.Single(BakExchangeStore.Live.AccountBids(SellerAccount, "ACTIVE"));
            Assert.True(offer.SellingOgrines);
            Assert.Equal(1000, offer.RemainingOgrines);
            Assert.Empty(BakExchangeStore.Live.AccountBids(BuyerAccount, "ACTIVE"));

            // Action 6: the buyer pays Kamas from their LIVE character, not a
            // different account or its BaK Kama buffer.
            await DispatchNative(buyerPipe, action: 6, ogrines: 1000);
            var updated = await buyerPipe.NextEvent<KamasUpdateEvent>();
            Assert.Equal(500_000, updated.Quantity);
            Assert.Equal(500_000, buyerPipe.Session.State.Kamas);
            Assert.Equal(500_000, BakExchangeStore.Live.CharacterKamas(BuyerAccount, Server, buyer));
            Assert.Equal(0, BakExchangeStore.Live.Buffer(BuyerAccount, Server).Kamas);
            Assert.Equal(500_000, BakExchangeStore.Live.Buffer(SellerAccount, Server).Kamas);
            Assert.Equal("SOLD", BakExchangeStore.Live.GetBid(offer.Id).Status);
            Assert.Single(BakExchangeStore.Live.Purchases(BuyerAccount, Server));

            // Network retries may recover a recent receipt but never debit twice.
            await DispatchNative(buyerPipe, action: 6, ogrines: 1000);
            var again = await buyerPipe.NextEvent<KamasUpdateEvent>();
            Assert.Equal(500_000, again.Quantity);
            Assert.Equal(500_000, BakExchangeStore.Live.CharacterKamas(BuyerAccount, Server, buyer));
            Assert.Single(BakExchangeStore.Live.Purchases(BuyerAccount, Server));
        }
        finally
        {
            DatabaseManager.DeleteCharacter(seller, SellerAccount);
            DatabaseManager.DeleteCharacter(buyer, BuyerAccount);
        }
    }

    [Fact]
    public async Task Game_socket_kama_listing_escrows_authenticated_character_once()
    {
        const long account = 8_900_012_903;
        long character = NewCharacter(account, "Bak-Other-Socket", 1_000_000);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(account, character, Map,
                "Bak-Other-Socket");
            pipe.Session.State.Kamas = 1_000_000;

            await DispatchNative(pipe, action: 3, ogrines: 1000);
            Assert.Equal(500_000, (await pipe.NextEvent<KamasUpdateEvent>()).Quantity);
            var offer = Assert.Single(BakExchangeStore.Live.AccountBids(account, "ACTIVE"));
            Assert.False(offer.SellingOgrines);
            Assert.Equal(500_000, BakExchangeStore.Live.CharacterKamas(account, Server, character));
            Assert.Equal(0, BakExchangeStore.Live.Buffer(account, Server).Kamas);

            // Duplicate listing cannot charge a second 500k.
            await DispatchNative(pipe, action: 3, ogrines: 1000);
            Assert.Equal(500_000, BakExchangeStore.Live.CharacterKamas(account, Server, character));
            var canceled = BakExchangeStore.Live.CancelBid(account, offer.Id);
            Assert.Equal("CANCELED", canceled.Status);
            Assert.Equal(500_000, BakExchangeStore.Live.Buffer(account, Server).Kamas);
        }
        finally
        {
            DatabaseManager.DeleteCharacter(character, account);
        }
    }
}
