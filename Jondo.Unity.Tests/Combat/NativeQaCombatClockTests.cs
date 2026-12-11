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

    [Fact]
    public void Independent_solos_must_be_distinct_from_each_other_and_the_existing_qa_group()
    {
        string path = Path.GetTempFileName();
        try
        {
            (long Account, long Character)[] existing = [(44, 55), (45, 56)];
            File.WriteAllText(path, """
                { "independentSoloCharacters": [
                    { "accountId": 46, "characterId": 57 },
                    { "accountId": 47, "characterId": 58 }
                ] }
                """);
            Assert.Equal(new (long, long)[] { (46, 57), (47, 58) },
                NativeQaCombatClock.ReadIndependentSolos(path, existing));

            foreach (string invalid in new[]
            {
                """{ "independentSoloCharacters": [{ "accountId": 44, "characterId": 57 }] }""",
                """{ "independentSoloCharacters": [{ "accountId": 46, "characterId": 56 }] }""",
                """{ "independentSoloCharacters": [{ "accountId": 46, "characterId": 57 }, { "accountId": 46, "characterId": 58 }] }""",
                """{ "independentSoloCharacters": [{ "accountId": 46, "characterId": 57 }, { "accountId": 47, "characterId": 57 }] }""",
            })
            {
                File.WriteAllText(path, invalid);
                Assert.Empty(NativeQaCombatClock.ReadIndependentSolos(path, existing));
            }
        }
        finally { File.Delete(path); }
    }

    static FightInstance Solo(out Fighter player)
    {
        var fight=new FightInstance(55,1);
        player=new Fighter{Id=55,MaxHP=100,CurrentHP=100};
        fight.AddPlayer(player);
        fight.AddMonster(new Fighter{Id=-1,IsMonster=true,MaxHP=100,CurrentHP=100});
        return fight;
    }

    [Fact]
    public void Only_exact_all_local_selected_party_can_use_the_QA_clock()
    {
        var fight=Solo(out var primary);
        var helper=new Fighter{Id=66,MaxHP=100,CurrentHP=100};
        fight.AddPlayer(helper);
        (long Account,long Character)[] selected=[(44,55),(45,66)];
        (long Account,long Character,string Ip)? Resolve(long id)
            => id==55 ? (44,55,"127.0.0.1") : id==66 ? (45,66,"::1") : null;
        bool Eligible(Fighter f,long a,long c,string ip="127.0.0.1")
            => NativeQaCombatClock.EligibleGroup(selected,fight,f,a,c,ip,Resolve);
        Assert.True(Eligible(primary,44,55));
        Assert.True(Eligible(helper,45,66));
        Assert.False(Eligible(primary,45,55));
        Assert.False(Eligible(helper,45,66,"192.0.2.1"));
        Assert.False(NativeQaCombatClock.EligibleGroup(selected,fight,primary,44,55,"127.0.0.1",
            id=>id==66?(45,66,"192.0.2.1"):Resolve(id)));
        Assert.False(NativeQaCombatClock.EligibleGroup(selected,fight,primary,44,55,"127.0.0.1",
            id=>id==66?(46,66,"::1"):Resolve(id)));
        Assert.False(NativeQaCombatClock.EligibleGroup(selected,fight,primary,44,55,"127.0.0.1",
            id=>id==66?null:Resolve(id)));
        fight.Reglas=FightRules.Desafio;
        Assert.False(Eligible(primary,44,55));
        fight.Reglas=FightRules.ContraMonstruos;
        fight.AddPlayer(new Fighter{Id=77,MaxHP=100,CurrentHP=0});
        Assert.False(Eligible(primary,44,55));
        Assert.False(Eligible(helper,45,66));
    }

    [Fact]
    public void Controlled_summons_use_only_their_actual_local_QA_owner()
    {
        var fight=Solo(out var primary);
        var helper=new Fighter{Id=66,MaxHP=100,CurrentHP=100};
        fight.AddPlayer(helper);
        var dagon=new Fighter{Id=-2,IsMonster=true,MonsterId=5123,Invocador=55,
            MaxHP=1600,CurrentHP=1600,MaxMP=4,CurrentMP=4};
        fight.JoinBeside(dagon);
        Assert.Same(primary,NativeQaCombatClock.ControlledQaPlayer(fight,dagon,55));
        Assert.Null(NativeQaCombatClock.ControlledQaPlayer(fight,dagon,66));
        Assert.Null(NativeQaCombatClock.ControlledQaPlayer(fight,fight.Rojo[0],55));
        Assert.Null(NativeQaCombatClock.ControlledQaPlayer(fight,new Fighter{
            Id=-3,Invocador=55,MaxHP=100,CurrentHP=100,MaxMP=4},55));
        (long Account,long Character)[] selected=[(44,55),(45,66)];
        var owner=NativeQaCombatClock.ControlledQaPlayer(fight,dagon,55);
        (long Account,long Character,string Ip)? Resolve(long id)
            => id==55 ? (44,55,"127.0.0.1") : id==66 ? (45,66,"::1") : null;
        Assert.True(NativeQaCombatClock.EligibleGroup(selected,fight,owner,44,55,"127.0.0.1",Resolve));
        Assert.False(NativeQaCombatClock.EligibleGroup(selected,fight,owner,44,55,"192.0.2.1",Resolve));
        fight.Reglas=FightRules.Desafio;
        Assert.False(NativeQaCombatClock.EligibleGroup(selected,fight,owner,44,55,"127.0.0.1",Resolve));
        fight.Reglas=FightRules.ContraMonstruos;
        dagon.Autonomous=true;
        Assert.Null(NativeQaCombatClock.ControlledQaPlayer(fight,dagon,55));
        dagon.Autonomous=false;
        dagon.TeamId=1;
        Assert.Null(NativeQaCombatClock.ControlledQaPlayer(fight,dagon,55));
        dagon.TeamId=0;
        dagon.CurrentHP=0;
        Assert.Null(NativeQaCombatClock.ControlledQaPlayer(fight,dagon,55));
    }

    [Fact]
    public void Configured_group_does_not_enable_a_helper_solo_or_an_incomplete_group()
    {
        var fight=Solo(out var primary);
        (long Account,long Character)[] selected=[(44,55),(45,66)];
        Assert.False(NativeQaCombatClock.EligibleGroup(selected,fight,primary,44,55,"127.0.0.1",
            id=>(44,55,"127.0.0.1")));
        Assert.True(NativeQaCombatClock.Eligible(Selected,fight,primary,44,55,"127.0.0.1"));
    }

    [Fact]
    public void Optional_group_config_requires_distinct_positive_account_and_character_pairs()
    {
        var path=Path.GetTempFileName();
        try
        {
            File.WriteAllText(path,"{\"groupMembers\":[{\"accountId\":45,\"characterId\":66}]}");
            Assert.Equal(new (long,long)[]{(44,55),(45,66)},NativeQaCombatClock.ReadGroup(path,Selected));
            foreach(var bad in new[]{"{}","{\"groupMembers\":[]}",
                "{\"groupMembers\":[{\"accountId\":44,\"characterId\":66}]}",
                "{\"groupMembers\":[{\"accountId\":45,\"characterId\":55}]}",
                "{\"groupMembers\":[{\"accountId\":0,\"characterId\":66}]}",
                "{\"groupMembers\":[{\"accountId\":45,\"characterId\":66},{\"accountId\":45,\"characterId\":77}]}",
                "{\"groupMembers\":[{}]}"})
            {
                File.WriteAllText(path,bad);
                Assert.Empty(NativeQaCombatClock.ReadGroup(path,Selected));
            }
        }
        finally { File.Delete(path); }
    }
}
