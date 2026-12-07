using System.IO;
using Jondo.Unity.Server.Network;
using Jondo.Unity.World.Fights;
using Xunit;

namespace Jondo.Unity.Tests.Combat;

public sealed class NativeQaCombatClockTests
{
    private static readonly (long, long) Selected = (44, 55);

    [Theory]
    [InlineData(44,55,"127.0.0.1",true)]
    [InlineData(44,55,"::1",true)]
    [InlineData(44,55,"::ffff:127.0.0.1",true)]
    [InlineData(45,55,"127.0.0.1",false)]
    [InlineData(44,56,"127.0.0.1",false)]
    [InlineData(44,55,"192.0.2.1",false)]
    [InlineData(44,55,"",false)]
    public void Only_the_explicit_local_character_is_eligible(long account,long character,string ip,bool expected)
    {
        var fight = Solo(out var player);
        Assert.Equal(expected,NativeQaCombatClock.Eligible(Selected,fight,player,account,character,ip));
        Assert.False(NativeQaCombatClock.Eligible(default,fight,player,account,character,ip));
    }

    [Fact]
    public void Pvp_other_players_bots_and_monster_turns_are_excluded()
    {
        var fight = Solo(out var player);
        Assert.False(NativeQaCombatClock.Eligible(Selected,fight,fight.Rojo[0],44,55,"127.0.0.1"));
        fight.Reglas=FightRules.Desafio;
        Assert.False(NativeQaCombatClock.Eligible(Selected,fight,player,44,55,"127.0.0.1"));
        fight.Reglas=FightRules.ContraMonstruos;
        fight.AddPlayer(new Fighter{Id=56,MaxHP=100,CurrentHP=0});
        Assert.False(NativeQaCombatClock.Eligible(Selected,fight,player,44,55,"127.0.0.1"));
    }

    [Fact]
    public void Invalid_or_missing_configuration_is_off()
    {
        var path=Path.GetTempFileName();
        try
        {
            foreach (var invalid in new[]{"{}", "null", "{", "{\"accountId\":44,\"characterId\":0}"})
            {
                File.WriteAllText(path,invalid);
                Assert.Equal(default((long,long)),NativeQaCombatClock.Read(path));
            }
            File.WriteAllText(path,"{\"accountId\":44,\"characterId\":55}");
            Assert.Equal(Selected,NativeQaCombatClock.Read(path));
        }
        finally { File.Delete(path); }
        Assert.Equal(default((long,long)),NativeQaCombatClock.Read(path));
    }

    static FightInstance Solo(out Fighter player)
    {
        var fight=new FightInstance(55,1);
        player=new Fighter{Id=55,MaxHP=100,CurrentHP=100};
        fight.AddPlayer(player);
        fight.AddMonster(new Fighter{Id=-1,IsMonster=true,MaxHP=100,CurrentHP=100});
        return fight;
    }
}
