using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Protocol.Game.Wire;
using Jondo.Unity.Server.Network;
using Xunit;

namespace Jondo.Unity.Server.Tests;

public sealed class ShopRemodelSelectionTests
{
    private static readonly GameCodec Codec = new();
    private const long CharacterId = 9_130_000_001;
    private static readonly CharacterRemodelingInformation Model = new("Remodeled", 1, [0x01112233],
        null, 0, Gender.Female, 8);

    [Fact]
    public void Pending_projection_exposes_the_native_remodel_case_and_detaches_colors()
    {
        int[] colors = [0x01112233];
        var model = Model with { Colors = colors, CharacterToRemodelInformation = new(8, 31) };
        var projection = new CharacterListMessages(_ => throw new Exception("No ordinary look for pending remodel"), _ => model);
        var snapshot = projection.Snapshot([new() { Id = CharacterId }]);
        colors[0] = 0;
        var character = Assert.Single(snapshot.Characters);
        Assert.Equal(CharacterId, character.Id);
        var offered = Assert.IsType<CharacterComplementCaseCharacterRemodelingInformation>(character.ComplementCase).Value;
        Assert.Equal(new[] { 0x01112233 }, offered.Colors);
        Assert.Equal(new CharacterToRemodelInformation(8, 31), offered.CharacterToRemodelInformation);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task Only_authenticated_selection_phase_can_apply(bool authenticated, bool inWorld)
    {
        var session = new GameSession(Codec, _ => throw new Exception("No frame expected"));
        if (authenticated) session.BindAccount(9_130_000_002, 290);
        if (inWorld) { session.State.CharacterId = CharacterId; session.EnterWorld(); }
        var backend = new Backend();
        var result = await new GameEntryService(session, backend).HandleAsync(new(Request(), -42));
        Assert.Equal(GameEntryResult.Close, result);
        Assert.Empty(backend.Calls);
    }

    [Theory]
    [InlineData(9_130_000_099, true, false)]
    [InlineData(0, false, true)]
    public async Task Invalid_identity_or_unearned_change_never_selects(long nestedId, bool allowed, bool callsApply)
    {
        var frames = new List<GamePayload>();
        var session = new GameSession(Codec, bytes => { frames.Add(Codec.Decode(bytes).Content); return Task.CompletedTask; });
        session.BindAccount(9_130_000_002, 290);
        var backend = new Backend { Allow = allowed };
        var result = await new GameEntryService(session, backend).HandleAsync(new(Request(nestedId), 0));
        Assert.Equal(GameEntryResult.Handled, result);
        Assert.Equal(callsApply ? new[] { "apply" } : Array.Empty<string>(), backend.Calls);
        Assert.IsType<CharacterSelectionEventCaseError>(Assert.Single(frames));
        Assert.False(session.HasCharacter);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(CharacterId)]
    public async Task Successful_remodel_commits_before_selection_and_world_entry(long nestedId)
    {
        var session = new GameSession(Codec, _ => Task.CompletedTask);
        session.BindAccount(9_130_000_002, 290);
        var backend = new Backend { Allow = true };
        Assert.Equal(GameEntryResult.Handled,
            await GameNodeProxy.DispatchTypedAsync(session, new(Request(nestedId), -42),
                new GameEntryService(session, backend)));
        Assert.Equal(new[] { "apply", "select", "abandon" }, backend.Calls);
        Assert.Equal(CharacterId, session.CharacterId);
        Assert.True(session.IsInWorld);
    }

    private static CharacterSelectionWithRemodelRequest Request(long nestedId = 0)
        => new(new(nestedId, new CharacterComplementCaseCharacterRemodelingInformation(Model)), CharacterId);

    private sealed class Backend : IGameEntryBackend
    {
        public bool Allow { get; init; }
        public List<string> Calls { get; } = [];
        public bool RemodelCharacter(GameSession session, long id, CharacterRemodelingInformation model)
        { Assert.Equal(CharacterId, id); Assert.Equal(Model, model); Calls.Add("apply"); return Allow; }
        public bool SelectCharacter(GameSession session, long id)
        { Calls.Add("select"); session.State.CharacterId = id; return true; }
        public Task AbandonFightAsync(long id) { Calls.Add("abandon"); return Task.CompletedTask; }
        public DbCharacter? FindCharacter(long id) => new() { Id = id, AccountId = 9_130_000_002, ServerId = 290, Name = "Remodeled" };
        public void LoadCharacterState(GameSession session, DbCharacter character) { }
        public bool BindTicket(GameSession session, IdentificationRequest request) => false;
        public Task CloseOtherSessionsAsync(GameSession session) => Task.CompletedTask;
        public IReadOnlyList<DbCharacter> GetCharacters(GameSession session) => [];
        public bool CanResumeFight(long id) => false;
        public bool ResumeFight(GameSession session, long id) => false;
        public Task SendWelcomeAsync(GameSession session, IReadOnlyList<DbCharacter> characters, bool withList) => Task.CompletedTask;
        public Task SendCharacterListAsync(GameSession session, IReadOnlyList<DbCharacter> characters, bool withInitialization) => Task.CompletedTask;
        public Task AnnounceMapPresenceAsync(GameSession session, DbCharacter character) => Task.CompletedTask;
        public Task SendInitialStateAsync(GameSession session, DbCharacter character) => Task.CompletedTask;
        public Task RestoreGuildRaidAsync(GameSession session) => Task.CompletedTask;
        public Task NotifyGuildConnectionAsync(long id) => Task.CompletedTask;
        public Task NotifyFriendsAsync(long id) => Task.CompletedTask;
        public Task RestoreRemodelAsync(GameSession session, DbCharacter character) => Task.CompletedTask;
        public Task SendMapInitializationAsync(GameSession session, DbCharacter character) => Task.CompletedTask;
        public Task<bool> TrySendFightMapAsync(GameSession session, GameRequest request) => Task.FromResult(false);
        public Task SendMapInformationAsync(GameSession session, DbCharacter character) => Task.CompletedTask;
        public Task TickAlterationsAsync(GameSession session) => Task.CompletedTask;
        public Task SendReturnToSelectionAsync(GameSession session) => Task.CompletedTask;
        public void PrepareReturnToSelection(GameSession session) { }
        public Task RemoveFromMapAsync(GameSession session) => Task.CompletedTask;
        public string WelcomeMessage => "";
    }
}
