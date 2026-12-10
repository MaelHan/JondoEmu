using System.Linq;
using Jondo.Unity.Protocol;
using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Handlers;
using Xunit;

namespace Jondo.Unity.Tests.Social;

public sealed class StaffIdentityTests
{
    [Theory]
    [InlineData(Hierarchy.RolePlayer, false)]
    [InlineData(Hierarchy.RoleModerator, true)]
    [InlineData(Hierarchy.RoleGameMaster, false)]
    [InlineData(Hierarchy.RoleAdmin, true)]
    public void Staff_form_targets_only_self_outside_fights(Hierarchy rank, bool allowed)
    {
        Assert.Equal(allowed, StaffAppearance.MayChange(rank, "LocalStaff", "LocalStaff", false));
        Assert.False(StaffAppearance.MayChange(rank, "LocalStaff", "SomeoneElse", false));
        Assert.False(StaffAppearance.MayChange(rank, "LocalStaff", "LocalStaff", true));
        Assert.Equal(allowed, StaffAppearance.MayChange(rank, "LocalStaff", "[LocalStaff]", false));
    }

    [Theory]
    [InlineData(Hierarchy.RolePlayer, false, false)]
    [InlineData(Hierarchy.RoleModerator, true, false)]
    [InlineData(Hierarchy.RoleGameMaster, false, false)]
    [InlineData(Hierarchy.RoleAdmin, true, true)]
    public void Admin_has_both_forms_but_moderator_only_lion(Hierarchy rank, bool lion, bool eagle)
    {
        Assert.Equal(lion, StaffAppearance.MayUse(rank, StaffForm.Lion));
        Assert.Equal(eagle, StaffAppearance.MayUse(rank, StaffForm.Eagle));
        Assert.Equal(lion ? StaffAppearance.ModeratorLion : null, StaffAppearance.LookFor(rank, StaffForm.Lion));
        if (!eagle) Assert.Null(StaffAppearance.LookFor(rank, StaffForm.Eagle));
        Assert.Equal(lion, StaffAppearance.MayUse(rank, StaffForm.Normal));
        Assert.Equal(StaffForm.Lion, StaffAppearance.Parse("lion"));
        Assert.Equal(StaffForm.Eagle, StaffAppearance.Parse("aigle"));
        Assert.Equal(StaffForm.Normal, StaffAppearance.Parse("off"));
        Assert.Null(StaffAppearance.Parse("bad"));
    }

    [Theory]
    [InlineData("staffform", "eagle @[Seth]", 2, true)]
    [InlineData("staffform", "aigle", 2, true)]
    [InlineData("staffform", "lion", 2, false)]
    [InlineData("staffform", "eagle @[Seth]", 5, false)]
    [InlineData("whois", "eagle", 2, false)]
    public void Staff_console_distinguishes_denied_eagle_from_success(string verb, string rest, int role, bool denied)
        => Assert.Equal(denied, StaffConsoleHandler.EagleDenied(verb, rest, role));

    [Fact]
    public void Eagle_default_is_the_native_anemo_model()
    {
        Assert.Equal("{705||0=7274551}", StaffAppearance.AdministratorEagle);
        Assert.Equal(705, MonsterMessages.Look(StaffAppearance.AdministratorEagle, false).Bones);
        Assert.Null(StaffAppearance.LookFor(Hierarchy.RoleModerator, StaffForm.Eagle));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{\"administratorEagleLook\":\"{705||0=7274551}\"}")]
    public void Verified_eagle_is_available_on_a_headless_server(string? configuration)
    {
        var root = Directory.CreateTempSubdirectory("jondo-staff-eagle-");
        try
        {
            string file = Path.Combine(root.FullName, "staff_appearance.json");
            string content = Path.Combine(root.FullName, "absent-client-content");
            if (configuration != null) File.WriteAllText(file, configuration);
            Assert.False(Directory.Exists(content));
            Assert.Equal(StaffAppearance.AdministratorEagle,
                StaffAppearance.LookFor(Hierarchy.RoleAdmin, StaffForm.Eagle, file, content));
            Assert.Null(StaffAppearance.LookFor(Hierarchy.RoleModerator, StaffForm.Eagle, file, content));
        }
        finally { root.Delete(recursive: true); }
    }

    [Theory]
    [InlineData("{\"administratorEagleLook\":null}")]
    [InlineData("{\"administratorEagleLook\":\"\"}")]
    [InlineData("{\"administratorEagleLook\":\"{0}\"}")]
    [InlineData("{\"administratorEagleLook\":\"{1150}\"}")]
    [InlineData("{\"administratorEagleLook\":\"{705||0=1}\"}")]
    [InlineData("not-json")]
    public void Invalid_or_unavailable_custom_eagle_stays_refused(string configuration)
    {
        var root = Directory.CreateTempSubdirectory("jondo-staff-eagle-");
        try
        {
            string file = Path.Combine(root.FullName, "staff_appearance.json");
            string content = Path.Combine(root.FullName, "absent-client-content");
            File.WriteAllText(file, configuration);
            Assert.False(Directory.Exists(content));
            Assert.Null(StaffAppearance.LookFor(Hierarchy.RoleAdmin, StaffForm.Eagle, file, content));
        }
        finally { root.Delete(recursive: true); }
    }

    [Fact]
    public void Staff_names_and_titles_derive_from_the_rank_and_not_ownership_of_cosmetics()
    {
        Assert.Equal("Seth", StaffIdentity.DisplayName("Seth", Hierarchy.RolePlayer));
        Assert.Equal("[Seth]", StaffIdentity.DisplayName("Seth", Hierarchy.RoleModerator));
        Assert.Equal("[Seth]", StaffIdentity.DisplayName("[Seth]", Hierarchy.RoleAdmin));
        Assert.Equal(215, StaffIdentity.TitleFor(Hierarchy.RoleModerator));
        Assert.Null(StaffIdentity.TitleFor(Hierarchy.RolePlayer));
        Assert.Equal(9530, MonsterMessages.Look(StaffAppearance.ModeratorLion, false).Bones);
        Assert.Equal(2, CommandHandler.RequiredRole(".staffform"));
    }

    [Theory]
    [InlineData(0, Hierarchy.RolePlayer, false)]
    [InlineData(1, Hierarchy.RolePlayer, false)]
    [InlineData(2, Hierarchy.RoleModerator, true)]
    [InlineData(3, Hierarchy.RoleGameMasterPadawan, true)]
    [InlineData(4, Hierarchy.RoleGameMaster, true)]
    [InlineData(5, Hierarchy.RoleAdmin, true)]
    [InlineData(6, Hierarchy.RolePlayer, false)]
    [InlineData(99, Hierarchy.RolePlayer, false)]
    public void Only_known_staff_ranks_mark_public_chat(int role, Hierarchy expected, bool staff)
    {
        var rank = StaffIdentity.Rank(role);
        Assert.Equal(expected, rank);
        Assert.Equal(staff, StaffIdentity.PublicStaffMessage(rank, 0));
        Assert.False(StaffIdentity.PublicStaffMessage(rank, 5));
        var packet = ProtoMessage.Parse(ConnectionProtocol.BuildChatLine("LocalStaff", 1, 2, "Bonjour", 0,
            fromAdmin: StaffIdentity.PublicStaffMessage(rank, 0)));
        Assert.Equal(staff, packet.Fields.Any(f => f.FieldNumber == 10 && f.VarIntValue == 1));
    }
}
