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
    private const int OrdinaryTitle = 214, OrdinaryOrnament = 13;
    private const string LegacyOutfit = "retired-staff-cosmetics-fixture";
    private const string LegacyLook = """
        {"Head":7,"Body":123,"Idle":901,"Colors":[16777215,123456],"Title":60000,"Ornament":60001,
        "Garments":[{"Slot":6,"Uid":7654321,"Gid":456,"Hidden":true}],"Aura":47}
        """;

    public StaffCosmeticsTests()
    {
        // Run the focused suite with a disposable JONDO_EMULATOR_ROOT. All fixture
        // rows are additionally isolated by their character/account identifiers.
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
        Outfits.Initialize();
        Titles.Initialize();
    }

    public void Dispose()
    {
        Execute(Paths.WorldConnectionString, """
            DELETE FROM CharacterOutfits WHERE CharacterId=$id;
            DELETE FROM CharacterTitles WHERE CharacterId=$id;
            DELETE FROM CharacterAppearance WHERE CharacterId=$id;
            DELETE FROM CharacterWardrobe WHERE CharacterId=$id;
            DELETE FROM Characters WHERE Id=$id;
            """, Character);
        Execute(Paths.AuthConnectionString, "DELETE FROM Accounts WHERE Id=$id;", Account);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(99)]
    [InlineData(-1)]
    public void Retired_ids_are_unavailable_and_never_granted_for_any_account_role(int role)
    {
        SetRole(role);
        Assert.False(Titles.HasTitle(Title));
        Assert.False(Titles.HasOrnament(Ornament));
        Assert.True(Titles.HasTitle(0));
        Assert.True(Titles.HasOrnament(0));
        Assert.True(Titles.HasTitle(OrdinaryTitle));
        Assert.True(Titles.HasOrnament(OrdinaryOrnament));
        Assert.DoesNotContain((long)Title, Titles.All);
        Assert.DoesNotContain((long)Ornament, Titles.AllOrnaments);

        Titles.Grant(Character, [Title, OrdinaryTitle]);
        Assert.Equal(new long[] { OrdinaryTitle }, Titles.OwnedBy(Character));
        Assert.False(Titles.Knows(Character, Title));
        Assert.True(Titles.Knows(Character, OrdinaryTitle));
        Assert.Equal(0, StoredTitleCount(Title));

        // Also filter a historical or explicitly supplied list before its native packet.
        var offered = WardrobeMessages.Owned([OrdinaryTitle, Title], [OrdinaryOrnament, Ornament]);
        Assert.Equal(new[] { OrdinaryTitle }, offered.Titles);
        Assert.Equal(new[] { OrdinaryOrnament }, offered.Ornaments);
    }

    [Theory]
    [InlineData(Roles.Jugador)]
    [InlineData(Roles.Moderador)]
    [InlineData(Roles.Administrador)]
    public async Task Forged_choices_do_not_change_an_existing_native_draft(int role)
    {
        SetRole(role);
        Wardrobe.SaveTitle(Character, OrdinaryTitle);
        Wardrobe.SaveOrnament(Character, OrdinaryOrnament);
        await using var pipe = await ClientPipe.OpenAsync(Account, Character, 990_600_002, enterWorld: false);
        using var context = SessionContext.Push(pipe.Session);
        await WardrobeHandler.ChooseTitleAsync(pipe.ToClient,
            ConnectionProtocol.Push(Op.Lze, Pb.New().Var(1, Title).Build()));
        await WardrobeHandler.ChooseOrnamentAsync(pipe.ToClient,
            ConnectionProtocol.Push(Op.Lwm, Pb.New().Var(2, Ornament).Build()));
        Assert.Equal(OrdinaryTitle, pipe.Session.State.WardrobeDraftTitle);
        Assert.Equal(OrdinaryOrnament, pipe.Session.State.WardrobeDraftOrnament);
        Assert.False(pipe.FromServer.DataAvailable);
        Assert.Equal((OrdinaryTitle, OrdinaryOrnament), ReadStored());
    }

    [Fact]
    public void Historical_reads_hide_only_retired_fields_without_rewriting_the_database()
    {
        SeedLegacy();
        Assert.Equal((0, 0), Wardrobe.Of(Character));
        Assert.Equal((Title, Ornament), ReadStored());
        Assert.Equal(new long[] { OrdinaryTitle }, Titles.OwnedBy(Character));
        Assert.False(Titles.Knows(Character, Title));
        Assert.Equal(1, StoredTitleCount(Title)); // Ignored, not destructively migrated on a read.

        var outfit = Assert.Single(Outfits.Of(Character), o => o.Uuid == LegacyOutfit);
        Assert.NotNull(outfit.Kept);
        Assert.Equal((0, 0), (outfit.Kept.Title, outfit.Kept.Ornament));
        Assert.Equal((7, 123, 901, 47), (outfit.Kept.Head, outfit.Kept.Body, outfit.Kept.Idle, outfit.Kept.Aura));
        Assert.Equal(new long[] { 16777215, 123456 }, outfit.Kept.Colors);
        Assert.Equal(new Wardrobe.Worn(6, 7654321, 456, true), Assert.Single(outfit.Kept.Garments));
        Assert.Equal(LegacyLook, ReadLook(LegacyOutfit));
        Assert.Equal(37, Wardrobe.CardBackgroundOf(Character));
    }

    [Fact]
    public void Ownership_initialization_does_not_regrant_a_retired_equipped_title()
    {
        Execute(Paths.WorldConnectionString,
            "INSERT INTO CharacterWardrobe (CharacterId, TitleId, OrnamentId) VALUES ($id, 60000, 60001);", Character);
        Titles.Initialize();
        Assert.Equal(0, StoredTitleCount(Title));
        Assert.Equal((Title, Ornament), ReadStored());
        Assert.Equal((0, 0), Wardrobe.Of(Character));
    }

    [Fact]
    public void Persistence_and_saved_outfit_creation_neutralize_only_the_retired_slots()
    {
        Wardrobe.SaveTitle(Character, OrdinaryTitle);
        Wardrobe.SaveOrnament(Character, OrdinaryOrnament);
        Wardrobe.SaveTitle(Character, Title);
        Assert.Equal((0, OrdinaryOrnament), ReadStored());
        Wardrobe.SaveOrnament(Character, Ornament);
        Assert.Equal((0, 0), ReadStored());
        Wardrobe.SaveTitle(Character, OrdinaryTitle);
        Wardrobe.SaveOrnament(Character, OrdinaryOrnament);
        Assert.Equal((OrdinaryTitle, OrdinaryOrnament), ReadStored());

        var original = new Outfits.Look(7, 123, 901, [16777215, 123456], Title, Ornament,
            [new Wardrobe.Worn(6, 7654321, 456, true)], 47);
        var created = Outfits.Create(Character, "Keep ordinary appearance", -1, original);
        Assert.NotNull(created?.Kept);
        Assert.Equal(original with { Title = 0, Ornament = 0 }, created.Kept);
        var reread = Assert.Single(Outfits.Of(Character), o => o.Uuid == created.Uuid);
        Assert.Equal((0, 0), (reread.Kept!.Title, reread.Kept.Ornament));
        Assert.Equal(123, reread.Kept.Body);
        Assert.Equal(original.Garments, reread.Kept.Garments);
    }

    [Fact]
    public void Detached_outfit_snapshot_filters_retired_slots_and_preserves_other_cosmetics()
    {
        var look = new Outfits.Look(7, 123, 901, [16777215], Title, Ornament, [], 47);
        var messages = new WardrobeMessages(new SnapshotBackend(look));
        var character = DatabaseManager.GetCharacterById(Character)!;
        var snapshot = messages.Outfit(character,
            new Outfits.Outfit(LegacyOutfit, 1, "Unchanged", 9, true, DateTime.UtcNow, look));
        Assert.Null(snapshot.TitleId);
        Assert.Null(snapshot.OrnamentId);
        Assert.Equal(47, snapshot.AuraEmoteId);
        Assert.Equal(123, snapshot.BodyId);
        Assert.Equal("Unchanged", snapshot.Name);
        Assert.Equal(9, snapshot.PictogramId);
    }

    [Theory]
    [InlineData(Roles.Jugador)]
    [InlineData(Roles.Moderador)]
    [InlineData(Roles.Administrador)]
    public async Task Native_ordinary_choices_and_removal_still_persist(int role)
    {
        SetRole(role);
        foreach (bool equip in new[] { true, false })
        {
            var codec = new StopAtAnnouncement();
            await using var pipe = await ClientPipe.OpenAsync(Account, Character, 990_600_001,
                codec: codec, enterWorld: false);
            using var context = SessionContext.Push(pipe.Session);
            int title = equip ? OrdinaryTitle : 0, ornament = equip ? OrdinaryOrnament : 0;
            await WardrobeHandler.ChooseTitleAsync(pipe.ToClient,
                ConnectionProtocol.Push(Op.Lze, equip ? Pb.New().Var(1, title).Build() : []));
            await pipe.Next(Op.Lxa);
            await WardrobeHandler.ChooseOrnamentAsync(pipe.ToClient,
                ConnectionProtocol.Push(Op.Lwm, equip ? Pb.New().Var(2, ornament).Build() : []));
            await pipe.Next(Op.Lyv);
            var failure = await Assert.ThrowsAsync<IOException>(() =>
                WardrobeHandler.SaveAsync(pipe.Session, ConnectionProtocol.Push(Op.Lxs, [])));
            Assert.Same(codec.Failure, failure);
            Assert.Equal((title, ornament), ReadStored());
            Assert.Equal((title, ornament), Wardrobe.Of(Character));
        }
    }

    [Theory]
    [InlineData(Roles.Jugador)]
    [InlineData(Roles.Moderador)]
    [InlineData(Roles.Administrador)]
    public async Task Stale_removed_draft_is_rejected_even_for_staff(int role)
    {
        SetRole(role);
        SeedLegacy();
        await using var pipe = await ClientPipe.OpenAsync(Account, Character, 990_600_003, enterWorld: false);
        pipe.Session.State.IsWardrobeDraftLoaded = true;
        pipe.Session.State.WardrobeDraftTitle = Title;
        pipe.Session.State.WardrobeDraftOrnament = Ornament;
        await WardrobeHandler.SaveAsync(pipe.Session, ConnectionProtocol.Push(Op.Lxs, []));
        var answer = ProtoMessage.Parse(await pipe.Next(Op.Lyu));
        Assert.DoesNotContain(answer.Fields, f => f.FieldNumber == 1 && f.VarIntValue != 0);
        Assert.Equal((Title, Ornament), ReadStored());
        Assert.Equal((0, 0), Wardrobe.Of(Character));
    }

    private static void SeedLegacy()
    {
        Execute(Paths.WorldConnectionString, """
            INSERT INTO CharacterWardrobe (CharacterId, TitleId, OrnamentId, CardBackground)
                VALUES ($id, 60000, 60001, 37);
            INSERT INTO CharacterTitles (CharacterId, TitleId) VALUES ($id, 60000), ($id, 214);
            """, Character);
        using var db = new SqliteConnection(Paths.WorldConnectionString);
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = """
            INSERT INTO CharacterOutfits (Uuid, CharacterId, Number, Name, Icon, Favorite, Created, Look)
                VALUES ($uuid, $id, 2, 'Legacy fixture', 9, 1, '2026-12-10T00:00:00Z', $look);
            """;
        command.Parameters.AddWithValue("$uuid", LegacyOutfit);
        command.Parameters.AddWithValue("$id", Character);
        command.Parameters.AddWithValue("$look", LegacyLook);
        command.ExecuteNonQuery();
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

    private static long StoredTitleCount(int title)
    {
        using var db = new SqliteConnection(Paths.WorldConnectionString);
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM CharacterTitles WHERE CharacterId=$id AND TitleId=$title;";
        command.Parameters.AddWithValue("$id", Character);
        command.Parameters.AddWithValue("$title", title);
        return (long)command.ExecuteScalar()!;
    }

    private static string ReadLook(string uuid)
    {
        using var db = new SqliteConnection(Paths.WorldConnectionString);
        db.Open();
        using var command = db.CreateCommand();
        command.CommandText = "SELECT Look FROM CharacterOutfits WHERE Uuid=$uuid;";
        command.Parameters.AddWithValue("$uuid", uuid);
        return (string)command.ExecuteScalar()!;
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

    private sealed class SnapshotBackend(Outfits.Look look) : IWardrobeMessagesBackend
    {
        public Outfits.Look Worn(DbCharacter character) => look;
        public IReadOnlyList<long> Colors(DbCharacter character, Outfits.Look value) => value.Colors;
        public EntityLook Look(DbCharacter character, Outfits.Look value, bool kept) => new([], 3, 1, [], [], []);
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
