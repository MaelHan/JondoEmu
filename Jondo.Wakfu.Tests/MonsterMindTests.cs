using Jondo.Wakfu.Protocol.Messages;
using Jondo.Wakfu.Server.Data;
using Jondo.Wakfu.Server.Fights;
using Jondo.Wakfu.Server.World;
using static Jondo.Wakfu.Tests.SpellRunTests;

namespace Jondo.Wakfu.Tests;

public sealed class MonsterMindTests
{
    private static readonly FightSpell Shot = Spell(Does(EffectKind.FireDamage, Enemy, 5)) with
    {
        Power = 5, MinRange = 1, MaxRange = 4, Cost = 3,
    };

    [Fact]
    public void A_nearer_enemy_off_the_line_does_not_hide_a_clear_shot()
    {
        var (fight, me, near, far) = Met(Shot with { InLineOnly = true }, (1, 1), (3, 0));
        var start = me.Cell;
        MonsterMind.Play(fight, me);
        Assert.Equal(start, me.Cell);
        Assert.Equal(100, near.Health);
        Assert.Equal(90, far.Health);
        Assert.Equal(0, me.ActionPoints);
    }

    [Fact]
    public void A_limit_on_one_target_still_allows_a_second_target()
    {
        var (fight, me, near, far) = Met(Shot with { PerTarget = 1 }, (1, 0), (3, 0));
        MonsterMind.Play(fight, me);
        Assert.Equal((95, 95, 0), (near.Health, far.Health, me.ActionPoints));
    }

    [Fact]
    public void Another_enemy_can_be_hit_after_the_first_falls()
    {
        var (fight, me, near, far) = Met(Shot, (1, 0), (3, 0));
        near.Hurt(95);
        MonsterMind.Play(fight, me);
        Assert.False(near.Alive);
        Assert.Equal(95, far.Health);
    }

    [Fact]
    public void The_cost_of_the_current_cast_decides_whether_a_monster_can_afford_it()
    {
        var expensive = Shot with { Cost = 7, Others = [("GetCharac(\"MP\", \"caster\") >= 2", Shot with { MovementCost = 2 })] };
        var (fight, me, near, far) = Met(expensive, (1, 0), (3, 0));
        MonsterMind.Play(fight, me);
        Assert.Equal((95, 100, 3, 1), (near.Health, far.Health, me.ActionPoints, me.MovementPoints));
    }

    [Fact]
    public void A_cost_increase_does_not_make_the_monster_retry_a_rejected_cast()
    {
        var spell = Shot with { Others = [("GetCharac(\"MP\", \"caster\") >= 2", Shot with { Cost = 7 })] };
        var (fight, me, near, far) = Met(spell, (1, 0), (3, 0));
        MonsterMind.Play(fight, me);
        Assert.Equal((100, 100, 6), (near.Health, far.Health, me.ActionPoints));
    }

    [Fact]
    public void The_cost_is_checked_again_after_spending_movement_points()
    {
        var spell = Shot with { Others = [("GetCharac(\"MP\", \"caster\") >= 2", Shot with { Cost = 0, MovementCost = 2 })] };
        var (fight, me, near, far) = Met(spell, (1, 0), (3, 0));
        MonsterMind.Play(fight, me);
        Assert.Equal((85, 100, 0, 1), (near.Health, far.Health, me.ActionPoints, me.MovementPoints));
    }

    [Fact]
    public void A_free_spell_with_a_per_turn_limit_cannot_exceed_it_by_switching_targets()
    {
        var (fight, me, near, far) = Met(Shot with { Cost = 0, PerTurn = 1 }, (1, 0), (3, 0));
        MonsterMind.Play(fight, me);
        Assert.Equal((95, 100, 6), (near.Health, far.Health, me.ActionPoints));
    }

    [Fact]
    public void A_spell_that_pays_for_itself_cannot_keep_a_turn_going()
    {
        var spell = Shot with { Effects = [.. Shot.Effects, Does(EffectAction.ActionPointsGain, EffectTargets.Caster, 3)] };
        var (fight, me, near, far) = Met(spell, (1, 0), (3, 0));
        MonsterMind.Play(fight, me);
        Assert.Equal((95, 100, 6), (near.Health, far.Health, me.ActionPoints));
    }

    private sealed class Rolls : Random
    {
        public int Count { get; private set; }
        public override int Next(int maxValue) => maxValue == 17 ? Count++ % 17 : base.Next(maxValue);
    }

    [Fact]
    public void A_cast_condition_is_not_rolled_again_after_the_spell_is_chosen()
    {
        var rolls = new Rolls();
        var spell = Shot with { Others = [("GetRandomNumber(17) > 0", Shot with { Cost = 7 })] };
        var caster = new Challenger(-1, ActorKind.Monster, 1, 10, new Place(1, 0, 0, 0)) { Health = 100, ActionPoints = 6, Spells = [spell] };
        var target = caster with { Id = -2, Place = new Place(1, 1, 0, 0), Health = 1 };
        var fight = new Fight(1, new Arena(caster.Place, null), [caster], [target], new HandClock(), _ => Task.CompletedTask) { Lots = rolls };
        MonsterMind.Play(fight, fight.Fighters[0]);
        Assert.False(fight.Fighters[1].Alive);
        Assert.Equal(1, rolls.Count);
    }
}
