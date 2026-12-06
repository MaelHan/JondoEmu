using System;
using System.Linq;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Xunit;

namespace Jondo.Unity.Tests.Quests
{
    /// <summary>
    /// Champallucination's pre-quest mushrooms: native map assets and real
    /// inventory trade, not a magic quest flag or a free finished stew.
    /// </summary>
    [Collection("MapManager")]
    public sealed class TebesFungusQuestTests
    {
        private static void Load()
        {
            MapManager.Initialize();
            InteractiveMessages.Forget();
            Interactives.Initialize();
            TeleportManager.Initialize();
            Resources.Initialize();
            InteractiveRegistry.Initialize();
        }

        [Theory]
        [InlineData(180357120L, 510426, 18840)]
        [InlineData(181145600L, 510424, 18841)]
        [InlineData(181142536L, 510425, 18842)]
        public void Every_distinct_fungus_is_harvested_on_its_native_client_map(long map, int element, int item)
        {
            Load();
            var station = InteractiveMessages.Of(map, element);
            Assert.NotNull(station);
            Assert.Equal(new[] { (item, 1) }, station!.Gives);
            Assert.Empty(station.Takes);
            Assert.Contains("Qa!1863", station.Criterion);
            Assert.Empty(InteractiveMessages.HandOut(station, i => i == item ? 1 : 0));
            var declared = MapInteractiveMessages.Snapshot(map, 0).Elements.Single(x => x.ElementId == element);
            Assert.Contains(InteractiveMessages.Skill, declared.EnabledSkills.Select(s => s.SkillId));
        }

        [Fact]
        public void Stew_requires_and_spends_all_three_mushrooms_and_cannot_be_conjured_twice()
        {
            Load();
            var stew = InteractiveMessages.Of(180356612L, 510427);
            Assert.NotNull(stew);
            Assert.Equal(new[] { (18843, 1) }, stew!.Gives);
            Assert.Equal(new[] { (18840, 1), (18841, 1), (18842, 1) }, stew.Takes);
            Assert.Contains("PO=18840&PO=18841&PO=18842", stew.Criterion);
            Assert.Equal(new[] { (18843, 1) }, InteractiveMessages.HandOut(stew, _ => 0));
            Assert.Empty(InteractiveMessages.HandOut(stew, i => i == 18843 ? 1 : 0));
            var declared = MapInteractiveMessages.Snapshot(180356612L, 0).Elements.Single(x => x.ElementId == 510427);
            Assert.Contains(InteractiveMessages.Skill, declared.EnabledSkills.Select(s => s.SkillId));
        }

        [Fact]
        public void Twenty_fungus_remains_are_required_before_the_quest_12405_collection_objective_closes()
        {
            Jondo.Unity.Server.Managers.Quests.Load();
            Jondo.Unity.Server.Managers.Quests.ReloadContent();
            var binding = Jondo.Unity.Server.Managers.Quests.Bindings.Of(12405);
            Assert.NotNull(binding);
            Assert.Equal(1863, binding!.QuestId);
            Assert.Equal(Jondo.Unity.World.Quests.QuestBindingKind.Gather, binding.Kind);
            Assert.Equal(18812, binding.ItemId);
            Assert.Equal(20, binding.GatherCount);
            Assert.Equal(new[] { 12404 }, binding.AfterObjectives);
        }

        [Fact]
        public void Stew_is_the_client_item_that_transforms_into_first_hallucination()
        {
            Assert.Equal(202, DatabaseManager.GetItemTemplateType(18843));
            var effects = DatabaseManager.GetItemEffectsData(DatabaseManager.GetItemTemplatePossibleEffects(18843));
            Assert.Contains(effects, e => e.EffectId == 209 && e.Value == 18844);
            Assert.Equal(202, DatabaseManager.GetItemTemplateType(18844));
        }
    }
}
