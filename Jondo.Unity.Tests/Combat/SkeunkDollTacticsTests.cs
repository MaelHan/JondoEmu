using System.Linq;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.World.Fights;
using Xunit;

namespace Jondo.Unity.Tests.Combat
{
    public sealed class SkeunkDollTacticsTests
    {
        [Fact]
        public void Coupe_faim_targets_a_summon_instead_of_the_player()
        {
            var doll = new Fighter
            {
                Id = -1, TeamId = 1, CellId = 187, IsMonster = true, MonsterId = 676,
                Level = 120, MaxHP = 2200, CurrentHP = 2200, MaxAP = 4, CurrentAP = 4,
            };
            foreach (int spell in new[] { 710, 711 })
            {
                doll.SpellIds.Add(spell);
                doll.SpellGrades[spell] = 1;
            }
            var player = new Fighter { Id = 10, TeamId = 0, CellId = 174, MaxHP = 2000, CurrentHP = 2000 };
            var summon = new Fighter
            {
                Id = -2, TeamId = 0, CellId = 201, IsMonster = true,
                Invocador = player.Id, MaxHP = 600, CurrentHP = 600,
            };
            var fight = new FightInstance(1, 1);
            fight.AddPlayer(player);
            fight.AddPlayer(summon);
            fight.AddMonster(doll);
            var board = new MonsterTactics.Board
            {
                Fighters = new[] { doll, player, summon },
                Reach = (row, caster, from, aim) => EffectEngine.ReachOf(fight, caster, row, from, aim),
            };
            var actions = MonsterTactics.Options(board, doll, FightHandler.TacticsOf(doll)).ToList();
            Assert.Contains(actions, action => action.Spell.Id == 710 && action.TargetCell == summon.CellId);
            Assert.DoesNotContain(actions, action => action.Spell.Id == 710 && action.TargetCell == player.CellId);
            Assert.DoesNotContain(actions, action => action.Spell.Id == 711);

            doll.LanzadosEsteTurno[710] = 1;
            var secondMeal = MonsterTactics.Next(board, doll, FightHandler.TacticsOf(doll));
            Assert.NotNull(secondMeal);
            Assert.Equal(710, secondMeal!.Spell.Id);

            doll.CurrentAP = 8;
            var next = MonsterTactics.Next(board, doll, FightHandler.TacticsOf(doll));
            Assert.NotNull(next);
            Assert.Equal(711, next!.Spell.Id);
        }
    }
}
