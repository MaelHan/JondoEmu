using Jondo.Unity.Server;
using Jondo.Unity.Server.Managers;
using Xunit;

namespace Jondo.Unity.Tests.Content
{
    /// <summary>
    /// The Gobball Headgear and its two neighbours, set by their place in a run of hats whose icons
    /// follow one another (16041-16043) in datos/equipment_skins.json.
    /// </summary>
    public class EquipmentSkinsTests
    {
        [Theory]
        [InlineData(2411, 239)] // Gobball Headgear, icon 16041
        [InlineData(2438, 240)] // Royal Gobball Headgear, icon 16042
        [InlineData(2447, 241)] // Jelleadgear, icon 16043
        public void The_hats_between_icons_16040_and_16044_show(int item, int skin)
        {
            Assert.Equal(skin, EquipmentSkins.SkinOf(item));
        }

        /// <summary>
        /// The Royal Gobball Cape (icon 17046) was left out for review at 122, the image pass's
        /// pick. The capes after it, 17047 to 17049, take their icon minus 16924, which gives 122
        /// too; the ones before it, up to 17044, take their icon minus 16925.
        /// </summary>
        [Fact]
        public void The_Royal_Gobball_Cape_shows()
        {
            Assert.Equal(122, EquipmentSkins.SkinOf(2445));
        }

        /// <summary>
        /// Discord hat v2: the client icon 16707 and skin 4455 contain the same orange cap,
        /// cream plume and violet ears. Its correct mapping was excluded as awaiting review.
        /// Exercise the equipment loader and complete look, including the reported Steamer breed.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void Director_Grunobs_hat_is_present_in_the_Steamer_equipment_look(int sex)
        {
            var look = CharacterLookBuilder.Build(new DbCharacter { Breed = 16, Sex = sex },
                CharacterLookPurpose.PresetEquipment, new()
                {
                    Equipment = new[] { (6, 26336) },
                });
            Assert.Contains(4455, look.Skins);
        }

        [Fact]
        public void The_Experimental_Wool_Shield_wears_the_Gobball_Shield()
        {
            Assert.Equal(EquipmentSkins.SkinOf(18666), EquipmentSkins.SkinOf(17628));
            Assert.Equal(67, EquipmentSkins.SkinOf(17628));
        }
    }
}
