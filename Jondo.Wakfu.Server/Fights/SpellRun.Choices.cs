using Jondo.Wakfu.Server.Data;

namespace Jondo.Wakfu.Server.Fights;

internal sealed partial class SpellRun
{
    internal bool CanSelect(Fighter caster, Fighter target, SpellEffect effect) =>
        TargetsOf(effect, new Scene(caster, target.Cell, null, spell.Level)).Contains(target);

    // A boss may have no ordinary attack. Look for an immediate blow, a loss
    // of armour or a forced move on the chosen enemy. Never execute a spell
    // just to find out, or consume chance rolls while planning.
    internal bool CanAffect(Fighter caster, Fighter enemy)
    {
        var aim = new Scene(caster, enemy.Cell, null, spell.Level, Facing: Fight.Towards(caster.Cell, enemy.Cell));
        Dictionary<int, int> granted = [];
        return spell.Effects.Any(effect => Useful(effect, aim, Deepest));

        bool Useful(SpellEffect effect, Scene scene, int depth)
        {
            if (depth == 0 || !effect.IsAt(scene.Level) || effect.Critical || effect.Waits
                || effect.Chance.At(scene.Level) < 100 || EffectAction.IsOnCells(effect)
                || effect.Criterion.Contains("GetRandomNumber", StringComparison.OrdinalIgnoreCase))
                return false;
            Fighter target = effect.Targets.HasFlag(EffectTargets.Caster) ? caster : enemy;
            if (!TargetsOf(effect, scene).Contains(target))
                return false;
            int Says(int index, int otherwise = 0) => ValueOf(effect, index, scene.Level) ?? otherwise;
            var next = scene with { Cell = target.Cell, Target = target };
            switch (effect.Action)
            {
                case EffectAction.Group:
                    if (Says(0) != 0 || Says(3) != 0 || Says(5) != 0)
                        return false;
                    break;
                case EffectAction.GroupOnTargets:
                    break;
                case EffectAction.OneAfterAnother:
                    // The second effect depends on what the first actually took.
                    return Within(effect, scene.Level).FirstOrDefault() is { } first && Useful(first, next, depth - 1);
                case EffectAction.PutState when target == caster:
                    // An earlier part of a combo can grant the state the next part reads.
                    if (Says(2, -1) is -1 or 100 && Says(1, 1) > 0 && spell.StateOf(Says(0)) is { } state
                        && !caster.Lasting.Any(each => each.State?.Immunities.Contains(state.Id) == true))
                        granted[state.Id] = Math.Min(Math.Max(1, state.MaxLevel), Says(1, 1));
                    return false;
                case EffectAction.TakeState when target == caster:
                    granted[Says(0)] = 0;
                    return false;
                case EffectAction.GroupByState:
                    Fighter holder = Says(7) == 1 ? caster : target;
                    int level = holder == caster && granted.TryGetValue(Says(6), out int put) ? put : holder.InState(Says(6))?.Level ?? 0;
                    if (level <= 0)
                        return false;
                    next = next with { Level = Says(9) + Says(8, 1) * level };
                    break;
                case EffectAction.ArmorLoss:
                    return target == enemy && enemy.Armor > 0 && Says(0) > 0;
                case EffectAction.Push or EffectAction.Pull:
                    return target == enemy && Says(0) > 0 && fight.CanShove(caster, enemy, effect.Action == EffectAction.Pull ? -Says(0) : Says(0));
                default:
                    return target == enemy && effect.DamageElement is not null && effect.Area == AreaShape.Point && Says(0) > 0;
            }
            return Within(effect, next.Level).Any(child => Useful(child, next, depth - 1));
        }
    }
}
