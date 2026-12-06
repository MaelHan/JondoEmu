using System.Diagnostics;
using Jondo.Unity.Launcher;
using Xunit;

namespace Jondo.Unity.Tests.Launcher;

public sealed class BackgroundQaLaunchTests
{
    [Theory]
    [InlineData(11L,"127.0.0.1",true,"11","52807",true)]
    [InlineData(12L,"127.0.0.1",true,"11","52807",false)]
    [InlineData(11L,"192.168.1.20",true,"11","52807",false)]
    [InlineData(11L,"127.0.0.1",false,"11","52807",false)]
    [InlineData(11L,"127.0.0.1",true,null,"52807",false)]
    [InlineData(11L,"127.0.0.1",true,"11",null,false)]
    [InlineData(11L,"127.0.0.1",true,"11","65536",false)]
    [InlineData(11L,"127.0.0.1",true,"11","80",false)]
    public void Synthetic_input_requires_an_explicit_matching_local_account(
        long account,string host,bool trusted,string? selected,string? port,bool allowed)
    {
        var start=new ProcessStartInfo("Dofus.exe");
        start.Environment["JONDO_INPUT_PORT"]="12345"; // inherited stale value
        Assert.Equal(allowed,LauncherService.ConfigureQaInput(start,account,host,trusted,selected,port));
        if(allowed)
        {
            Assert.Equal("52807",start.Environment["JONDO_INPUT_PORT"]);
            Assert.Equal(ProcessWindowStyle.Minimized,start.WindowStyle);
        }
        else
        {
            Assert.False(start.Environment.ContainsKey("JONDO_INPUT_PORT"));
            Assert.Equal(ProcessWindowStyle.Normal,start.WindowStyle);
        }
    }
}
