using Jondo.Shared;
using Jondo.Unity.Launcher;
using Jondo.Unity.Protocol;
using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Jondo.Unity.Tests.Social;

[Collection("forgemagic")]
public sealed class StaffCosmeticsTests : IDisposable
{
    private const long Account = 8_977_600_001, Character = 8_977_600_101;
    private const int Title = InfiniteStaffCosmetics.TitleId, Ornament = InfiniteStaffCosmetics.OrnamentId;

    public StaffCosmeticsTests()
    {
        // The focused runner uses a disposable JONDO_EMULATOR_ROOT. The same fixture
        // also works in the normal test database without changing any existing row.
        Execute(Paths.AuthConnectionString, """
            CREATE TABLE IF NOT EXISTS Accounts (Id INTEGER PRIMARY KEY, Login TEXT NOT NULL UNIQUE,
                Password TEXT NOT NULL, Nickname TEXT NOT NULL, Role INTEGER NOT NULL DEFAULT 1);
            INSERT INTO Accounts (Id, Login, Password, Nickname, Role)
                VALUES ($id, 'staff-cosmetics-fixture', 'not-a-login-secret', 'StaffCosmeticsFixture', 5);
            """, Account);
        Execute(Paths.WorldConnectionString, """
            CREATE TABLE IF NOT EXISTS Characters (Id INTEGER PRIMARY KEY, AccountId INTEGER NOT NULL,
                Name TEXT NOT NULL, Breed INTEGER NOT NULL, Sex INTEGER NOT NULL, Level INTEGER NOT NULL,
                ServerId INTEGER, LastConnection TEXT, HeadId INTEGER,
                Color1 INTEGER, Color2 INTEGER, Color3 INTEGER, Color4 INTEGER, Color5 INTEGER, Color6 INTEGER);
            INSERT INTO Characters (Id, AccountId, Name, Breed, Sex, Level, ServerId, HeadId)
                VALUES ($id, 8977600001, 'StaffCosmeticsFixture', 11, 0, 1, 1, 1);
            """, Character);
        Wardrobe.Initialize();
        Titles.Initialize();
    }

    public void Dispose()
    {
        Execute(Paths.WorldConnectionString, """
            DELETE FROM CharacterTitles WHERE CharacterId=$id;
            DELETE FROM CharacterWardrobe WHERE CharacterId=$id;
            DELETE FROM Characters WHERE Id=$id;
            """, Character);
        Execute(Paths.AuthConnectionString, "DELETE FROM Accounts WHERE Id=$id;", Account);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(99, false)]
    [InlineData(-1, false)]
    public void Only_canonical_moderator_and_administrator_roles_can_choose_staff_cosmetics(int role, bool allowed)
    {
        Assert.Equal(allowed, StaffCosmetics.MayUse(role));
        Assert.Equal(allowed, StaffCosmetics.MayChooseTitle(Title, role));
        Assert.Equal(allowed, StaffCosmetics.MayChooseOrnament(Ornament, role));
        Assert.True(StaffCosmetics.MayChooseTitle(0, role));
        Assert.True(StaffCosmetics.MayChooseOrnament(0, role));
        Assert.False(StaffCosmetics.MayChooseTitle(777777, role));
        Assert.False(StaffCosmetics.MayChooseOrnament(777777, role));
    }

    [Theory]
    [InlineData(Roles.Moderador)]
    [InlineData(Roles.Administrador)]
    public void Native_entry_grants_once_without_equipping_or_changing_the_official_catalogue(int role)
    {
        SetRole(role);
        var nativeTitles = Titles.All.ToArray();
        var nativeOrnaments = Titles.AllOrnaments.ToArray();
        var first = StaffCosmetics.Offered(Character, role);
        var again = StaffCosmetics.Offered(Character, role);
        Assert.Contains((long)Title, first.Titles);
        Assert.Contains((long)Ornament, first.Ornaments);
        Assert.Equal(first.Titles, again.Titles);
        Assert.Equal(first.Ornaments, again.Ornaments);
        Assert.Equal(new long[] { Title }, Titles.OwnedBy(Character));
        Assert.True(Titles.Knows(Character, Title));
        Assert.Equal((0, 0), Wardrobe.Of(Character));
        Assert.Equal(nativeTitles, Titles.All);
        Assert.Equal(nativeOrnaments, Titles.AllOrnaments);
        Assert.DoesNotContain((long)Title, nativeTitles);
        Assert.DoesNotContain((long)Ornament, nativeOrnaments);

        var ordinary = StaffCosmetics.Offered(Character, Roles.Jugador);
        Assert.DoesNotContain((long)Title, ordinary.Titles);
        Assert.DoesNotContain((long)Ornament, ordinary.Ornaments);
        Assert.True(Titles.Knows(Character, Title)); // Acquisition is retained, entitlement is checked separately.
    }

    [Theory]
    [InlineData(Roles.Moderador)]
    [InlineData(Roles.Administrador)]
    public async Task Native_choose_save_and_remove_survive_a_fresh_session(int role)
    {
        SetRole(role);
        StaffCosmetics.Offered(Character, role);
        foreach (bool equip in new[] { true, false })
        {
            var codec = new StopAtAnnouncement();
            await using var pipe = await ClientPipe.OpenAsync(Account, Character, 990_600_001,
                codec: codec, enterWorld: false);
            using var context = SessionContext.Push(pipe.Session);
            int title = equip ? Title : 0, ornament = equip ? Ornament : 0;
            // Unequipping uses the native empty payload, not a bespoke admin action.
            await WardrobeHandler.ChooseTitleAsync(pipe.ToClient,
                ConnectionProtocol.Push(Op.Lze, equip ? Pb.New().Var(1, title).Build() : []));
            await pipe.Next(Op.Lxa);
            await WardrobeHandler.ChooseOrnamentAsync(pipe.ToClient,
                ConnectionProtocol.Push(Op.Lwm, equip ? Pb.New().Var(2, ornament).Build() : []));
            await pipe.Next(Op.Lyv);
            Assert.Equal(equip ? (0, 0) : (Title, Ornament), Wardrobe.Of(Character));

            // Persistence is completed before live map notifications. Stop exactly there,
            // so this test never needs a running game world or modifies map state.
            var failure = await Assert.ThrowsAsync<IOException>(() =>
                WardrobeHandler.SaveAsync(pipe.Session, ConnectionProtocol.Push(Op.Lxs, [])));
            Assert.Same(codec.Failure, failure);
            Assert.Equal((title, ornament), ReadStored());
            Assert.Equal((title, ornament), Wardrobe.Of(Character)); // A separate DB read, as on reconnect.
            Assert.Equal(title == Title ? Title : StaffIdentity.TitleFor((Hierarchy)role) ?? 0,
                StaffCosmetics.MapTitle(title, (Hierarchy)role));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(99)]
    public async Task Forged_native_choices_do_not_change_the_draft_or_acknowledge_success(int role)
    {
        SetRole(role);
        await using var pipe = await ClientPipe.OpenAsync(Account, Character, 990_600_002, enterWorld: false);
        using var context = SessionContext.Push(pipe.Session);
        await WardrobeHandler.ChooseTitleAsync(pipe.ToClient,
            ConnectionProtocol.Push(Op.Lze, Pb.New().Var(1, Title).Build()));
        await WardrobeHandler.ChooseOrnamentAsync(pipe.ToClient,
            ConnectionProtocol.Push(Op.Lwm, Pb.New().Var(2, Ornament).Build()));
        Assert.Equal(0, pipe.Session.State.WardrobeDraftTitle);
        Assert.Equal(0, pipe.Session.State.WardrobeDraftOrnament);
        Assert.False(pipe.FromServer.DataAvailable);
        Assert.Equal((0, 0), ReadStored());
    }

    [Fact]
    public async Task Demotion_blocks_stale_drafts_saved_outfits_and_public_rendering()
    {
        SetRole(Roles.Administrador);
        StaffCosmetics.Offered(Character, Roles.Administrador);
        Wardrobe.SaveTitle(Character, Title);
        Wardrobe.SaveOrnament(Character, Ornament);
        await using var pipe = await ClientPipe.OpenAsync(Account, Character, 990_600_003, enterWorld: false);
        pipe.Session.State.IsWardrobeDraftLoaded = true;
        pipe.Session.State.WardrobeDraftTitle = Title;
        pipe.Session.State.WardrobeDraftOrnament = Ornament;

        SetRole(Roles.Jugador);
        await WardrobeHandler.SaveAsync(pipe.Session, ConnectionProtocol.Push(Op.Lxs, []));
        var answer = ProtoMessage.Parse(await pipe.Next(Op.Lyu));
        Assert.DoesNotContain(answer.Fields, f => f.FieldNumber == 1 && f.VarIntValue != 0);
        Assert.Equal((Title, Ornament), ReadStored()); // Rejected save does not claim to change the wardrobe.
        Assert.Equal(0, StaffCosmetics.MapTitle(Title, Hierarchy.RolePlayer));
        Assert.Equal(0, StaffCosmetics.VisibleOrnament(Ornament, Roles.Jugador));
        var ordinary = StaffCosmetics.Offered(Character, Roles.Jugador);
        Assert.DoesNotContain((long)Title, ordinary.Titles);
        Assert.DoesNotContain((long)Ornament, ordinary.Ornaments);

        // These are also the persistence entry points used by saved outfits/builds.
        Wardrobe.SaveTitle(Character, Title);
        Wardrobe.SaveOrnament(Character, Ornament);
        Assert.Equal((0, 0), ReadStored());
    }

    [Fact]
    public void Equipped_custom_title_wins_over_the_native_moderator_label_and_removal_restores_identity()
    {
        Assert.Equal(Title, StaffCosmetics.MapTitle(Title, Hierarchy.RoleModerator));
        Assert.Equal(Title, StaffCosmetics.MapTitle(Title, Hierarchy.RoleAdmin));
        Assert.Equal(215, StaffCosmetics.MapTitle(0, Hierarchy.RoleModerator));
        Assert.Equal(0, StaffCosmetics.MapTitle(0, Hierarchy.RoleAdmin));
        Assert.Equal(333, StaffCosmetics.MapTitle(Title, Hierarchy.RoleGameMasterPadawan));
        Assert.Equal(334, StaffCosmetics.MapTitle(Title, Hierarchy.RoleGameMaster));
    }

    private static void SetRole(int role)
    {
        using var db = new SqliteConnection(Paths.AuthConnectionString);
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = "UPDATE Accounts SET Role=$role WHERE Id=$id;";
        command.Parameters.AddWithValue("$role", role);
        command.Parameters.AddWithValue("$id", Account);
        Assert.Equal(1, command.ExecuteNonQuery());
    }

    private static (int Title, int Ornament) ReadStored()
    {
        using var db = new SqliteConnection(Paths.WorldConnectionString);
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = "SELECT TitleId, OrnamentId FROM CharacterWardrobe WHERE CharacterId=$id;";
        command.Parameters.AddWithValue("$id", Character);
        using var reader = command.ExecuteReader();
        return reader.Read() ? (reader.GetInt32(0), reader.GetInt32(1)) : (0, 0);
    }

    private static void Execute(string connection, string sql, long id)
    {
        using var db = new SqliteConnection(connection);
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    private sealed class StopAtAnnouncement : IGameCodec
    {
        internal readonly IOException Failure = new("Stop before map notification");
        public byte[] Encode(GameFrame frame)
        {
            Assert.IsType<TitleSelectedEvent>(frame.Content);
            throw Failure;
        }
        public GameFrame Decode(ReadOnlySpan<byte> packet) => throw new NotSupportedException();
    }
}
