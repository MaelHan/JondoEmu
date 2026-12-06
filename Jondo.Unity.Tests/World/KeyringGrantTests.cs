using System.Linq;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Xunit;

namespace Jondo.Unity.Tests.World
{
    /// <summary>Optional sandbox gifts are kept in the bag; normal progression earns the keyring.</summary>
    public class KeyringGrantTests
    {
        [Fact]
        public void Normal_progression_has_no_artificial_starting_bonuses()
        {
            var defaults = new ServerSettings();
            Assert.Equal(0L, defaults.StartingKamas);
            Assert.Equal(0, defaults.StartingScrollStats);
            Assert.False(defaults.StartingAdventurerSet);
            Assert.False(defaults.StartingKeyring);
            Assert.Empty(CharacterCreationHandler.StarterItemsFor(defaults));
        }

        [Theory]
        [InlineData(false, false, 0)]
        [InlineData(true, false, 6)]
        [InlineData(false, true, 1)]
        [InlineData(true, true, 7)]
        public void Sandbox_gifts_are_independent_options(bool set, bool keyring, int count)
        {
            var starter = CharacterCreationHandler.StarterItemsFor(new ServerSettings
                { StartingAdventurerSet = set, StartingKeyring = keyring });
            Assert.Equal(count, starter.Count);
            Assert.Equal(keyring, starter.Any(i => i.Gid == DungeonHandler.Keyring));
            Assert.All(starter, item => Assert.Equal(Equipment.Bag, item.Slot));
        }

        [Fact]
        public void A_new_character_starts_with_it_in_the_bag()
        {
            // In the BAG and not worn. Everything else in the adventurer set goes into a slot;
            // this one is a quest item that is never equipped and never spent.
            var starter = CharacterCreationHandler.StarterItemsFor(new ServerSettings { StartingAdventurerSet = true, StartingKeyring = true });

            Assert.Contains(starter, item => item.Gid == DungeonHandler.Keyring);
            Assert.Equal(Equipment.Bag,
                         starter.First(item => item.Gid == DungeonHandler.Keyring).Slot);
        }

        [Fact]
        public void And_it_is_the_item_the_dungeon_door_actually_looks_for()
        {
            // The one thing that could quietly break this: granting a different number from the one
            // TryTakeTheKey searches the bag for. They are the same constant, and this says so.
            Assert.Equal(10207, DungeonHandler.Keyring);
        }

        [Fact]
        public void Everything_a_new_character_gets_goes_into_the_bag()
        {
            // Including the adventurer set, which used to arrive already worn. Its six pieces ask
            // for level 4 to 9 and a new character is level 1, and writing them straight into the
            // database dressed the character in things the equip check would refuse -- so the
            // first time they took a piece off they could not put it back.
            //
            // A gift rather than a uniform: it sits in the bag and each piece goes on when the
            // level says so.
            var starter = CharacterCreationHandler.StarterItemsFor(new ServerSettings { StartingAdventurerSet = true, StartingKeyring = true });

            Assert.Equal(7, starter.Count);
            Assert.All(starter, item => Assert.Equal(Equipment.Bag, item.Slot));
        }

        [Fact]
        public void The_six_pieces_of_the_set_are_all_still_there()
        {
            // Moving them into the bag must not have lost any: set 5 is the amulet, ring, belt,
            // boots, hat and cloak.
            var set = CharacterCreationHandler.StarterItemsFor(new ServerSettings { StartingAdventurerSet = true, StartingKeyring = true })
                                              .Where(item => item.Gid != DungeonHandler.Keyring)
                                              .Select(item => item.Gid)
                                              .OrderBy(gid => gid)
                                              .ToArray();

            Assert.Equal(new[] { 2473, 2474, 2475, 2476, 2477, 2478 }, set);
        }
    }
}
