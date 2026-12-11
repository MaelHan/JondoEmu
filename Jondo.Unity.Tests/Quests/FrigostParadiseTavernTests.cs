using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Xunit;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.Quests;

[Collection(AlmanaxTests.AlmanaxClock)]
public sealed class FrigostParadiseTavernTests
{
    private const int JeanPierre = 1254;
    private const long Tavern = 54790159, Cellar = 54791183;

    [Theory]
    [InlineData(589, 1143)]
    [InlineData(614, 1125)]
    [InlineData(659, 1221)]
    public async Task Jean_Pierre_is_available_in_the_main_room_for_each_pending_quest(int quest, int step)
    {
        QuestEngine.Load();
        QuestEngine.ReloadContent();
        DatabaseManager.EnsureProgressionTables();
        MapManager.Initialize();
        Npcs.Initialize();

        long character = 8_906_010_000 + quest;
        await using var pipe = await ClientPipe.OpenAsync(character, character, Tavern);
        using var context = SessionContext.Push(pipe.Session);
        pipe.Session.State.CharacterLevel = 200;
        QuestEngine.LoadFrom(character);
        Assert.DoesNotContain(Npcs.OnMap(Tavern), actor => actor.NpcId == JeanPierre);

        QuestEngine.Log!.Restore(quest, step, null, false);

        Assert.Single(Npcs.OnMap(Tavern), actor => actor.NpcId == JeanPierre);
        Assert.DoesNotContain(Npcs.OnMap(Cellar), actor => actor.NpcId == JeanPierre);
    }
}
