using System;
using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Xunit;
using QuestEngine = Jondo.Unity.Server.Managers.Quests;

namespace Jondo.Unity.Tests.Quests;

[Collection("MapManager")]
public sealed class ChachaWalkBugReportTests
{
    private const long Account = 8_965_109_192;

    [Fact]
    public async Task Soki_uses_the_native_follower_look_and_the_temple_requires_him()
    {
        // Match production startup: compound follower effects retain their NPC kind.
        EffectFields.Initialize();
        Assert.True(EffectFields.TravelsWhole(SlotLooks.Follows));
        QuestEngine.Load();
        Npcs.Initialize();
        long character = DatabaseManager.CreateCharacter(Account, 1, "Soki-Walker", 4, 0, 1,
            new long[] { -1, -1, -1, -1, -1 }, 188746754, 300, 0, 0, Array.Empty<(int, int)>());
        Assert.True(character > 0);
        try
        {
            await using var pipe = await ClientPipe.OpenAsync(Account, character, 188746754, "Soki-Walker");
            using var context = SessionContext.Push(pipe.Session);
            pipe.Session.State.CharacterLevel = 200;
            QuestEngine.LoadFrom(character);
            var run = QuestEngine.Log!.Restore(1992, 2653, null, false);
            run.Done.Add(14154); // The meal was given; this reproduces the interrupted conversation.
            Assert.Contains(Npcs.OnMap(188746754), npc => npc.NpcId == 4467);

            pipe.Session.State.MapId = 191106048;
            await QuestEngine.OnMapEnteredAsync(pipe.Session, 191106048, 0);
            Assert.DoesNotContain(14201, run.Done);

            Assert.True(await QuestFollowers.GiveAsync(pipe.ToClient, 6768, 1));
            var follower = Assert.Single(Equipment.All, item => item.Template == 6768);
            Assert.Equal(SlotLooks.Follower, follower.Position);
            Assert.Contains(follower.Effects, effect => effect.Effect == SlotLooks.Follows
                && effect.DiceNum == SlotLooks.FollowerNpc && effect.Value == 4467);
            Assert.Contains(Npcs.EnsureTemplate(4467)!.Look, SlotLooks.FollowerLooks(SlotLooks.Current()));
            Assert.DoesNotContain(Npcs.OnMap(188746754), npc => npc.NpcId == 4467);

            await QuestEngine.OnMapEnteredAsync(pipe.Session, 191106048, 0);
            Assert.Contains(14201, run.Done);
            Assert.DoesNotContain(14202, run.Done);
            Assert.Equal(1, Equipment.HowMany(6768));
            await QuestEngine.OnMapEnteredAsync(pipe.Session, 191106048, 0);
            Assert.Equal(1, run.Done.Count(objective => objective == 14201));
            Assert.Equal(1, Equipment.HowMany(6768));
        }
        finally
        {
            DatabaseManager.DeleteCharacter(character, Account);
        }
    }
}
