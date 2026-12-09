using System;
using System.Collections.Generic;
using System.Linq;
using Jondo.Unity.Launcher;
using Jondo.Unity.World.Content;
using Jondo.Unity.World.Quests;
using Xunit;

namespace Jondo.Unity.Tests.Content;

public sealed class AstrubBugReportContentTests
{
    private sealed class Facts(int quest, params int[] done) : IQuestFacts
    {
        public int Level => 200;
        public long MapId => 0;
        public bool CarryingSoki { get; set; }
        public bool Finished(int id) => false;
        public bool Active(int id) => id == quest;
        public bool ObjectiveDone(int id) => done.Contains(id);
        public long? Count(string op, long key, string flag)
            => op == "PO" ? key == 6768 && CarryingSoki ? 1 : 0 : null;
    }

    private static NpcDialogue Tree(int npc, long map)
        => NpcDialogueContent.For(NpcDialogueContent.Load(Paths.ContentFile(NpcDialogueContent.AuthoredFile)), npc, map)!;

    private static NpcSpawn Spawn(int npc, long map)
    {
        var store = NpcSpawnContent.Load(null, Paths.ContentFile(NpcSpawnContent.AuthoredFile),
            null, null, Paths.ContentFile(NpcSpawnContent.OfficialFile));
        return Assert.Single(store.Rows, r => r.Key.MapId == map && r.Key.NpcId == npc).Value.Value;
    }

    [Theory]
    [InlineData(4383, 190842368, 14181, 14193, 300)]
    [InlineData(4384, 190841859, 14188, 14187, 272)]
    [InlineData(4386, 190840837, 14190, 14199, 314)]
    public void Holy_water_reveals_exactly_one_spirit_until_its_conversation_is_finished(int npc, long map, int usedWater, int finished, int expectedCell)
    {
        var spawn = Spawn(npc, map);
        Assert.Equal(expectedCell, spawn.Cell);
        Assert.False(QuestCriterion.Judge(spawn.Criterion, new Facts(2008)).Met);
        Assert.True(QuestCriterion.Judge(spawn.Criterion, new Facts(2008, usedWater)).Met);
        Assert.False(QuestCriterion.Judge(spawn.Criterion, new Facts(2008, usedWater, finished)).Met);
        Assert.False(QuestCriterion.Judge(spawn.Criterion, new Facts(0, usedWater)).Met);
    }

    [Fact]
    public void Klaus_can_be_challenged_again_after_a_loss_without_another_holy_water()
    {
        var line = Tree(4386, 190840837).Line(30614)!;
        bool Active(int q) => q == 2008;
        bool Shown(DialogueChoice c, params int[] done)
            => DialogueLine.Shows(c, Active, _ => false, (_, _) => true, (_, o) => done.Contains(o));
        Assert.DoesNotContain(line.Choices, c => c.Reply == 36951 && Shown(c));
        var first = Assert.Single(line.Choices, c => c.Reply == 36951 && Shown(c, 14190));
        Assert.Equal(14195, first.Completes);
        var retry = Assert.Single(line.Choices, c => c.Reply == 36951 && Shown(c, 14190, 14195));
        Assert.Equal(0, retry.Completes);
        Assert.DoesNotContain(line.Choices, c => c.Reply == 36951 && Shown(c, 14190, 14195, 14191));
    }

    [Theory]
    [InlineData(false, false, 30758)]
    [InlineData(true, false, 30760)]
    [InlineData(true, true, 30768)]
    public void Alberta_keeps_the_rumour_reply_during_each_class_quest_opening(bool classCouncilDone, bool classQuestDone, long expectedLine)
    {
        var tree = Tree(4315, 188743681);
        bool Finished(int q) => q == 2009 && classCouncilDone || q == 938 && classQuestDone;
        var line = tree.OpeningFor(17, q => q == 1977, Finished, (_, _) => true, (_, o) => o == 14111)!;
        Assert.Equal(expectedLine, line.Message);
        Assert.Contains(38051L, line.RepliesFor(q => q == 1977, Finished, (_, _) => true, (_, o) => o == 14111));
        Assert.DoesNotContain(38051L, line.RepliesFor(q => q == 1977, Finished, (_, _) => true, (_, o) => o is 14111 or 14113));
    }

    [Fact]
    public void Sel_Dawa_keeps_the_rumour_reply_after_his_class_quest()
    {
        var tree = Tree(4319, 191106050);
        bool Active(int q) => q == 1977;
        bool Finished(int q) => q == 1974;
        var line = tree.OpeningFor(12, Active, Finished, (_, _) => true, (_, o) => o == 14111)!;
        Assert.Equal(30820, line.Message);
        Assert.Contains(38049L, line.RepliesFor(Active, Finished, (_, _) => true, (_, o) => o == 14111));
        Assert.DoesNotContain(38049L, line.RepliesFor(Active, Finished, (_, _) => true,
            (_, o) => o is 14111 or 14112));
    }

    [Fact]
    public void Soki_remains_reachable_if_the_feeding_dialogue_was_interrupted_before_the_walk()
    {
        var spawn = Spawn(4467, 188746754);
        var waiting = new Facts(1992, 14154);
        Assert.True(QuestCriterion.Judge(spawn.Criterion, waiting).Met);
        var tree = Tree(4467, 188746754);
        var recovery = tree.OpeningFor(1, waiting.Active, waiting.Finished, (_, _) => true,
            (_, o) => waiting.ObjectiveDone(o), meets: criterion => QuestCriterion.Judge(criterion, waiting).Met)!;
        Assert.Equal(31596, recovery.Message);
        var follow = tree.Line(31597)!.Choice(38175)!;
        Assert.Equal(6768, follow.Gives);
        Assert.True(QuestCriterion.Judge(follow.Criterion, waiting).Met);
        waiting.CarryingSoki = true;
        Assert.False(QuestCriterion.Judge(follow.Criterion, waiting).Met);
        Assert.False(QuestCriterion.Judge(spawn.Criterion, waiting).Met);
        Assert.True(QuestCriterion.Judge(spawn.Criterion, new Facts(1992, 14154, 14205)).Met);
        Assert.False(DialogueLine.Shows(follow, waiting.Active, waiting.Finished, (_, _) => true,
            (_, o) => o is 14154 or 14205));
    }
    [Fact]
    public void Artempeth_reveals_successive_contacts_then_the_whole_resource_list()
    {
        Jondo.Unity.Server.Managers.Quests.Load();
        var step = Jondo.Unity.Server.Managers.Quests.Book!.Step(2630)!;
        var run = new QuestRun(1998, step.Id);
        foreach (int objective in new[] { 13857, 13858, 13859 }) run.Done.Add(objective);
        int[] Pending() => Jondo.Unity.Server.Managers.Quests.Shown(step, run,
            step.Objectives.Select(o => o.Id).ToArray(), _ => false)
            .Where(o => !run.Done.Contains(o)).ToArray();
        foreach (int contact in new[] { 13860, 13861, 13862, 13863 })
        {
            Assert.Equal(new[] { contact }, Pending());
            run.Done.Add(contact);
        }
        Assert.Equal(new[] { 13864, 13865, 13866, 13867 }, Pending());
        // The last ingredient is not sufficient to reveal the native craft objective:
        // its order row names 13867, while the other three ShowItems still block it.
        run.Done.Add(13867);
        Assert.Equal(new[] { 13864, 13865, 13866 }, Pending());
        Assert.DoesNotContain(13868, Pending());
        run.Done.Add(13864);
        Assert.Equal(new[] { 13865, 13866 }, Pending());
        run.Done.Add(13865);
        Assert.Equal(new[] { 13866 }, Pending());
        run.Done.Add(13866);
        Assert.Equal(new[] { 13868 }, Pending());
    }

}
