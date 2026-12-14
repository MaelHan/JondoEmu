using System;
using System.Collections.Generic;
using System.Linq;
using Jondo.Unity.Server.Managers;
using Xunit;
using Rarity = Jondo.Unity.Server.Managers.RandomLoot.Rarity;

namespace Jondo.Unity.Tests.Economy
{
    /// <summary>
    /// The server's random loot: two to five items around a beaten monster's level, by rarity,
    /// and once in two thousand a perfect piece with an exo AP or MP.
    /// </summary>
    [Collection("forgemagic")]
    public class RandomLootTests
    {
        private const int Strength = 118, StrengthMalus = 157;

        // Item types of the client's data: a hat, a potion, a pet, a dofus, a cosmetic hat, a trophy.
        private const int Hat = 16, Potion = 12, Pet = 18, Dofus = 23, CosmeticHat = 246, Trophy = 151;

        [Theory]
        [InlineData(0.0, Rarity.Creature)]
        [InlineData(0.099, Rarity.Creature)]
        [InlineData(0.1, Rarity.Cosmetic)]
        [InlineData(1.099, Rarity.Cosmetic)]
        [InlineData(1.1, Rarity.Equipment)]
        [InlineData(9.099, Rarity.Equipment)]
        [InlineData(9.1, Rarity.Consumable)]
        [InlineData(99.99, Rarity.Consumable)]
        public void Each_roll_lands_on_its_rarity(double roll, Rarity rarity)
            => Assert.Equal(rarity, RandomLoot.RarityFor(roll));

        /// <summary>Common consumables dominate the optional reward; rare guaranteed routes stay separate.</summary>
        [Fact]
        public void Bonus_loot_never_rolls_Dofus_legendary_or_perfect_AP_MP_equipment()
        {
            double worn = RandomLoot.Odds.Sum(o => o.Percent);
            Assert.Equal(9.1, worn, 6);
            Assert.Equal(0, RandomLoot.Odds.Single(x => x.Rarity == Rarity.Dofus).Percent);
            Assert.Equal(0, RandomLoot.Odds.Single(x => x.Rarity == Rarity.Legendary).Percent);
            Assert.Equal(0, RandomLoot.Odds.Single(x => x.Rarity == Rarity.Perfect).Percent);
            Assert.True(worn < 100 - worn);
        }

        [Fact]
        public void Levels_fit_by_rarity()
        {
            Assert.True(RandomLoot.Fits(Rarity.Equipment, 110, 100));
            Assert.True(RandomLoot.Fits(Rarity.Equipment, 90, 100));
            Assert.False(RandomLoot.Fits(Rarity.Equipment, 111, 100));
            Assert.False(RandomLoot.Fits(Rarity.Consumable, 89, 100));

            // Dofus come in steps, so twenty levels either way: a level-160 monster reaches the 180s.
            Assert.True(RandomLoot.Fits(Rarity.Dofus, 180, 160));
            Assert.True(RandomLoot.Fits(Rarity.Dofus, 140, 160));
            Assert.False(RandomLoot.Fits(Rarity.Dofus, 181, 160));

            // Mounts, pets and cosmetics do not grow with level: anything up to ten above.
            Assert.True(RandomLoot.Fits(Rarity.Creature, 20, 150));
            Assert.True(RandomLoot.Fits(Rarity.Cosmetic, 1, 200));
            Assert.False(RandomLoot.Fits(Rarity.Creature, 60, 49));
        }

        /// <summary>The families come from the client's item types and flags.</summary>
        [Fact]
        public void Items_take_their_rarity_from_the_client_s_data()
        {
            Assert.Equal(Rarity.Equipment, RandomLoot.RarityOf(Hat, 1024));
            Assert.Equal(Rarity.Legendary, RandomLoot.RarityOf(Hat, 2048));
            Assert.Null(RandomLoot.RarityOf(Hat, 16));                       // ethereal: it breaks
            Assert.Equal(Rarity.Cosmetic, RandomLoot.RarityOf(CosmeticHat, 0));
            Assert.Equal(Rarity.Creature, RandomLoot.RarityOf(Pet, 0));
            Assert.Equal(Rarity.Dofus, RandomLoot.RarityOf(Dofus, 0));
            Assert.Equal(Rarity.Consumable, RandomLoot.RarityOf(Potion, 1 | 1024));
            Assert.Null(RandomLoot.RarityOf(Potion, 1));                     // usable but not for sale
            Assert.Null(RandomLoot.RarityOf(Trophy, 0));

            Assert.True(RandomLoot.IsWorn(Hat));
            Assert.True(RandomLoot.IsWorn(Dofus));
            Assert.True(RandomLoot.IsWorn(Trophy));
            Assert.True(RandomLoot.IsWorn(CosmeticHat));
            Assert.False(RandomLoot.IsWorn(Potion));
        }

        /// <summary>The database's items: legendaries all at level 200, and something of every rarity.</summary>
        [Fact]
        public void The_database_has_something_of_every_rarity()
        {
            RandomLoot.Forget();
            string summary = RandomLoot.Summary();
            foreach (var rarity in new[] { Rarity.Consumable, Rarity.Equipment, Rarity.Cosmetic, Rarity.Creature,
                                           Rarity.Dofus, Rarity.Legendary })
                Assert.Matches($@"\b[1-9]\d* {rarity}\b", summary);
            Assert.Contains("25 Legendary", summary);
        }

        /// <summary>
        /// The game masters' pieces and the named ones are nobody's to find: the Anillote del Maestro
        /// Jambo (level 1, +300 to every characteristic, 2 AP) dropped to a level 5 player.
        /// </summary>
        [Fact]
        public void Nothing_kept_for_somebody_in_particular_drops()
        {
            RandomLoot.Forget();
            const int JambosRing = 9031, MightyCombatCat = 6894, SmallCombatCat = 6895, JivasAmulet = 2155;
            foreach (int gid in new[] { JambosRing, MightyCombatCat, SmallCombatCat, JivasAmulet })
                Assert.False(RandomLoot.CanDrop(gid), $"item {gid} can drop");
            Assert.True(RandomLoot.CanDrop(629));   // Sombrero Puntiagudo, an ordinary hat
        }

        [Fact]
        public void Optional_bonus_is_at_most_one_item_per_fight_and_two_percent_despite_boosts()
        {
            UseSmallWorld();
            var dice = new Random(7);
            Assert.Empty(RandomLoot.Roll(100, 0, dice));
            Assert.Equal(2, RandomLoot.CappedFightChance(10000));
            Assert.Equal(0, RandomLoot.CappedFightChance(double.NaN));
            int awarded = 0;
            for (int i = 0; i < 10000; i++)
            {
                var drops = RandomLoot.Roll(100, 100, dice);
                Assert.InRange(drops.Count, 0, 1);
                Assert.DoesNotContain(drops, drop => drop.Rarity is Rarity.Dofus or Rarity.Legendary or Rarity.Perfect);
                awarded += drops.Count;
            }
            Assert.InRange(awarded, 140, 260);
        }

        /// <summary>A rarity with nothing at the monster's level drops ordinary equipment, and that a consumable.</summary>
        [Fact]
        public void An_empty_rarity_falls_back_to_equipment_and_then_to_consumables()
        {
            RandomLoot.Use(new[] { new RandomLoot.Candidate(900101, 100, Rarity.Equipment) });
            var dice = new Random(3);
            for (int i = 0; i < 500; i++)
            {
                var drop = RandomLoot.Pick(100, dice);
                Assert.NotNull(drop);
                Assert.Equal(900101, drop.Value.Gid);
            }

            RandomLoot.Use(new[] { new RandomLoot.Candidate(900102, 100, Rarity.Consumable) });
            for (int i = 0; i < 500; i++) Assert.Equal(900102, RandomLoot.Pick(100, dice)?.Gid);

            // Far from every level, nothing.
            Assert.Null(RandomLoot.Pick(30, dice));
            RandomLoot.Forget();
        }

        /// <summary>Over many items the rarities come out at their odds.</summary>
        [Fact]
        public void The_rarities_come_out_at_their_odds()
        {
            UseSmallWorld();
            var dice = new Random(11);
            var counts = new Dictionary<Rarity, int>();
            const int picks = 200_000;
            for (int i = 0; i < picks; i++)
            {
                var drop = RandomLoot.Pick(100, dice).Value;
                counts.TryGetValue(drop.Rarity, out int n);
                counts[drop.Rarity] = n + 1;
            }
            double Share(Rarity r) => 100.0 * counts.GetValueOrDefault(r) / picks;
            Assert.InRange(Share(Rarity.Equipment), 7.7, 8.3);
            Assert.InRange(Share(Rarity.Cosmetic), 0.8, 1.2);
            Assert.InRange(Share(Rarity.Creature), 0.04, 0.16);
            Assert.Equal(0, Share(Rarity.Dofus));
            Assert.Equal(0, Share(Rarity.Legendary));
            Assert.Equal(0, Share(Rarity.Perfect));
            Assert.InRange(Share(Rarity.Consumable), 90.5, 91.3);
            RandomLoot.Forget();
        }

        /// <summary>Random monster rewards no longer mint perfect AP/MP exos.</summary>
        [Fact]
        public void Random_monster_bonus_cannot_create_a_perfect_exo()
        {
            Forgemagic.Declare(Strength, 1);
            Forgemagic.Declare(StrengthMalus, -1, bonusType: -1);
            Forgemagic.Declare(Forgemagic.ActionPoints, 100);
            Forgemagic.Declare(Forgemagic.MovementPoints, 90);
            var hat = new Forgemagic.Template
            {
                Gid = 900201, Level = 100, Type = Hat,
                Lines = new[]
                {
                    new Forgemagic.TemplateLine(Strength, 20, 40, 0),
                    new Forgemagic.TemplateLine(StrengthMalus, 5, 10, 0),
                    new Forgemagic.TemplateLine(Forgemagic.ActionPoints, 1, 1, 0),
                },
            };
            Forgemagic.Declare(hat);
            RandomLoot.Use(new[] { new RandomLoot.Candidate(hat.Gid, 100, Rarity.Equipment) });

            var dice = new Random(5);
            for (int i = 0; i < 20_000; i++)
            {
                var drop = RandomLoot.Pick(100, dice);
                Assert.NotNull(drop);
                Assert.Equal(Rarity.Equipment, drop.Value.Rarity);
                Assert.Equal(0, drop.Value.Exo);
            }

            // An ordinary piece rolls in its range, with no exo.
            for (int i = 0; i < 50; i++)
            {
                var rolled = RandomLoot.EffectsOf(hat, 0, dice);
                Assert.InRange(rolled.Single(e => e.Effect == Strength).Value, 20, 40);
                Assert.DoesNotContain(rolled, e => e.Effect == Forgemagic.MovementPoints);
            }
            RandomLoot.Forget();
        }

        /// <summary>One item of every rarity at level 100, whose equipment can be perfect.</summary>
        private static void UseSmallWorld()
        {
            Forgemagic.Declare(new Forgemagic.Template
            {
                Gid = 900001, Level = 100, Type = Hat,
                Lines = new[] { new Forgemagic.TemplateLine(Strength, 20, 40, 0) },
            });
            RandomLoot.Use(new[]
            {
                new RandomLoot.Candidate(900001, 100, Rarity.Equipment),
                new RandomLoot.Candidate(900002, 200, Rarity.Legendary),
                new RandomLoot.Candidate(900003, 100, Rarity.Legendary),
                new RandomLoot.Candidate(900004, 100, Rarity.Dofus),
                new RandomLoot.Candidate(900005, 20, Rarity.Creature),
                new RandomLoot.Candidate(900006, 1, Rarity.Cosmetic),
                new RandomLoot.Candidate(900007, 95, Rarity.Consumable),
            });
        }
    }
}
