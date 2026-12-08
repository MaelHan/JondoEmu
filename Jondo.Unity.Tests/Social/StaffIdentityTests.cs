using System.Linq;
using Jondo.Unity.Protocol;
using Jondo.Unity.Protocol.Game;
using Jondo.Unity.Server.Network;
using Xunit;

namespace Jondo.Unity.Tests.Social;

public sealed class StaffIdentityTests
{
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
