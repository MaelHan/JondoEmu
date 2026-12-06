using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.World.Fights;
using Xunit;

namespace Jondo.Unity.Tests.Combat
{
    [Collection("MapManager")]
    public sealed class TebesIncarnamDefeatTests
    {
        private const long Character = 8_900_102_620;
        private const long Island = 154010371, Pastures = 153879813, Militia = 153356292, Astrub = 191105026, External = 73400320;
        private static void Prepare()
        {
            if (MapManager.GetMapInfo(Militia) == null) MapManager.Initialize();
            Interactives.Initialize();
            SavedPositions.Forget(Character);
            Assert.NotNull(MapManager.GetMapInfo(Island));
            Assert.NotNull(MapManager.GetMapInfo(Militia));
            Assert.NotNull(MapManager.GetMapInfo(External));
            Assert.NotEmpty(Interactives.ZaapElements(Island));
        }

        [Theory]
        [InlineData(153356292L)]
        [InlineData(153356294L)]
        [InlineData(153357316L)]
        [InlineData(154010883L)]
        [InlineData(153879813L)]
        [InlineData(241443329L)]
        [InlineData(152834052L)]
        public void Defeat_in_Incarnam_does_not_expel_the_character_or_replace_the_saved_zaap(long origin)
        {
            Prepare();
            try
            {
                Assert.NotNull(MapManager.GetMapInfo(origin));
                var first = FightHandler.DefeatReturnPointOf(Character, origin);
                Assert.Equal(Island, first.Map);
                Assert.True(MapManager.IsCellWalkable(first.Map, first.Cell));
                Assert.Equal(Astrub, FightHandler.SavePointOf(Character).Map);
                Assert.Equal(0L, SavedPositions.Of(Character));

                SavedPositions.Save(Character, External);
                var second = FightHandler.DefeatReturnPointOf(Character, origin);
                Assert.Equal(Island, second.Map);
                Assert.Equal(External, SavedPositions.Of(Character));
                Assert.Equal(External, FightHandler.DefeatReturnPointOf(Character, Astrub).Map);
                Assert.Equal(External, FightHandler.SavePointOf(Character).Map);
            }
            finally { SavedPositions.Forget(Character); }
        }

        [Fact]
        public void Explicit_island_save_point_is_respected()
        {
            Prepare();
            try
            {
                SavedPositions.Save(Character, Pastures);
                var point = FightHandler.DefeatReturnPointOf(Character, Militia);
                Assert.Equal(Pastures, point.Map);
                Assert.True(MapManager.IsCellWalkable(point.Map, point.Cell));
                Assert.Equal(Pastures, SavedPositions.Of(Character));
            }
            finally { SavedPositions.Forget(Character); }
        }

        [Theory]
        [InlineData(241438721L)]
        [InlineData(241439745L)]
        [InlineData(241441793L)]
        public void Guided_tutorial_defeat_returns_to_the_room_not_Astrub(long room)
        {
            Prepare();
            try
            {
                Assert.Equal(536,MapManager.GetMapInfo(room)!.SubAreaId);
                var point = FightHandler.DefeatReturnPointOf(Character, room);
                Assert.Equal(room,point.Map);
                Assert.True(MapManager.IsCellWalkable(room,point.Cell));
                Assert.Equal(0L,SavedPositions.Of(Character));
            }
            finally { SavedPositions.Forget(Character); }
        }

        [Fact]
        public void Real_defeat_uses_the_roleplay_origin_not_the_arena_and_preserves_penalties()
        {
            Prepare();
            var session = GameSession.SinSocket();
            try
            {
                using var ctx = SessionContext.Push(session);
                session.State.CharacterId = Character;
                session.State.CharacterLevel = 3;
                session.State.MapId = Astrub;
                Energy.Set(Character, 10000);
                SavedPositions.Save(Character, External);
                var outcome=FightHandler.ApplyDefeat(Militia);
                Assert.Equal(Island, outcome.SavePointMap);
                Assert.Equal(ServerSettings.Current.NoEnergyLoss ? 0 : 30, outcome.EnergyLost);
                Assert.Equal(10000-outcome.EnergyLost,Energy.Of(Character));
                Assert.Equal(External,SavedPositions.Of(Character));
                Assert.Equal(DefeatPenalty.MissingLifeAfter(SessionContext.Current.Combat.GetPlayerMaxHp()),outcome.MissingLife);
            }
            finally
            {
                RestingLife.Clear(Character);
                Energy.Set(Character,10000);
                Energy.Forget(Character);
                SavedPositions.Forget(Character);
            }
        }
    }
}

