using System.Linq;
using System.Text.Json;
using System.IO;
using Jondo.Unity.Launcher;
using Xunit;

namespace Jondo.Unity.Tests.Content;

public sealed class AmaknaProtectorContinuationTests
{
    private static JsonElement[] Rows(string file,string list)
    {
        using var d=JsonDocument.Parse(File.ReadAllText(Paths.ContentFile(file)));
        return d.RootElement.GetProperty(list).EnumerateArray().Select(x=>x.Clone()).ToArray();
    }
    private static JsonElement Tree(int npc,long map)
        => Assert.Single(Rows("npcs/dialogues.json","dialogues"),r=>r.GetProperty("npc").GetInt32()==npc && r.GetProperty("map").GetInt64()==map);
    private static JsonElement Choice(int npc,long map,int msg,int reply)
        => Assert.Single(Assert.Single(Tree(npc,map).GetProperty("lines").EnumerateArray(),r=>r.GetProperty("message").GetInt32()==msg)
            .GetProperty("choices").EnumerateArray(),c=>c.GetProperty("reply").GetInt32()==reply);

    [Fact]
    public void Brumaire_uses_real_claw_and_Clothurd_preserves_existing_quests()
    {
        var exchange=Choice(2018,0,54510,73105);
        Assert.Equal(28248,exchange.GetProperty("takes").GetInt32());
        Assert.False(exchange.TryGetProperty("completes",out _));
        var claw=Choice(2018,0,54512,73103);
        Assert.Equal(14028,claw.GetProperty("gives").GetInt32());
        var reward=Choice(4111,54171984,54481,73063);
        Assert.Equal(14028,reward.GetProperty("takes").GetInt32());
        Assert.Equal(28698,reward.GetProperty("gives").GetInt32());
        Assert.Equal(18965,reward.GetProperty("completes").GetInt32());
        Assert.Contains("Qf=1327",reward.GetProperty("criterion").GetString()!);
        Assert.True(Tree(2018,0).GetProperty("lines").EnumerateArray().Any(x=>x.GetProperty("message").GetInt32()==29019));
    }

    [Theory]
    [InlineData(7321,88080650,72773,7759,-2488041)]
    [InlineData(7322,88080642,72775,7760,-2488042)]
    [InlineData(7323,88080645,72777,7761,-2488043)]
    [InlineData(7324,88213770,72779,7762,-2488044)]
    public void Each_giant_Champa_has_its_own_victory_mark(int npc,long map,int reply,int monster,int mark)
    {
        var row=Assert.Single(Rows("fights/npc_fights.json","fights"),r=>r.TryGetProperty("npc",out var n)&&n.GetInt32()==npc && r.GetProperty("map").GetInt64()==map && r.GetProperty("reply").GetInt32()==reply);
        Assert.Equal(mark,row.GetProperty("marks").GetInt32());
        Assert.Equal(monster,Assert.Single(row.GetProperty("monsters").EnumerateArray()).GetProperty("monster").GetInt32());
        Assert.Contains($"Ue!{mark}",row.GetProperty("criterion").GetString()!);
    }

    [Theory]
    [InlineData(220987905,534984,29420,29006)]
    [InlineData(220989957,534985,29421,29007)]
    [InlineData(220987913,534986,29422,29008)]
    [InlineData(221119493,534987,29423,29009)]
    public void Plantings_spend_two_real_ingredients_and_only_last_plant_reveals_sigil(long map,int element,int marker,int last)
    {
        var plant=Assert.Single(Rows("interactives/messages.json","messages"),r=>r.GetProperty("map").GetInt64()==map && r.GetProperty("element").GetInt32()==element);
        var cases=plant.GetProperty("cases").EnumerateArray().ToArray();
        Assert.Equal(2,cases.Length);
        foreach(var row in cases)
        {
            var criterion=row.GetProperty("criterion").GetString()!;
            Assert.Contains($"PO!{marker}",criterion);
            for(int j=0;j<4;j++) Assert.Contains($"Ue={-2488041-j}",criterion);
            Assert.Equal(new[]{29005,29419},row.GetProperty("takes").EnumerateArray().Select(x=>x.GetProperty("item").GetInt32()).ToArray());
        }
        Assert.Contains(cases[0].GetProperty("gives").EnumerateArray(),x=>x.GetProperty("item").GetInt32()==last);
        Assert.Single(cases[1].GetProperty("gives").EnumerateArray());
        var reward=Choice(7165,map,54290,72781);
        Assert.Equal(28690,reward.GetProperty("gives").GetInt32());
        Assert.Equal(18957,reward.GetProperty("completes").GetInt32());
        for(int j=0;j<4;j++)Assert.Contains($"PO={29420+j}",reward.GetProperty("criterion").GetString()!);
    }
    [Fact]
    public void Ulgrude_requires_paid_summons_and_real_used_fairy()
    {
        var fee=Choice(1286,54161193,53965,72349);
        Assert.Equal(1000,fee.GetProperty("buyPrice").GetInt32());
        Assert.Equal(-2488051,fee.GetProperty("marks").GetInt32());
        var reward=Choice(4128,54161193,54301,72790);
        Assert.Equal(29011,reward.GetProperty("takes").GetInt32());
        Assert.Equal(28691,reward.GetProperty("gives").GetInt32());
        Assert.Equal(18958,reward.GetProperty("completes").GetInt32());
        Assert.Contains("Ue=-2488053",reward.GetProperty("criterion").GetString()!);
        var bench=Assert.Single(Rows("interactives/workshops.json","stations"),r=>r.GetProperty("map").GetInt64()==14421249 && r.GetProperty("element").GetInt32()==455978);
        Assert.Contains(bench.GetProperty("skills").EnumerateArray(),x=>x.GetInt32()==151);
    }

    [Fact]
    public void Storm_fairy_gives_its_actual_marker_but_unknown_visual_items_are_not_consumed()
    {
        var effects=new Jondo.Unity.Server.DatabaseManager.ItemEffectData[] {
            new(){EffectId=237,DiceSide=28523}, new(){EffectId=209,DiceSide=1,Value=29011}, new(){EffectId=350}, new(){EffectId=3003} };
        Assert.Equal(new[]{(29011,1)},Jondo.Unity.Server.Handlers.BonusItemHandler.GivenItems(effects,29010));
        Assert.Null(Jondo.Unity.Server.Handlers.BonusItemHandler.GivenItems(effects,29012));
    }

    [Fact]
    public void Raval_requires_challenge_and_five_hundred_nuggets_after_boss()
    {
        var challenge=Choice(4292,220466176,54478,73057);
        Assert.Equal(-2488050,challenge.GetProperty("marks").GetInt32());
        var reward=Choice(4292,220468224,54463,72987);
        Assert.Equal(14635,reward.GetProperty("takes").GetInt32());
        Assert.Equal(500,reward.GetProperty("takesCount").GetInt32());
        Assert.Equal(28697,reward.GetProperty("gives").GetInt32());
        Assert.Equal(18964,reward.GetProperty("completes").GetInt32());
        Assert.Contains("Ue=-2488050",reward.GetProperty("criterion").GetString()!);
        Assert.Contains("PO>14635,499",reward.GetProperty("criterion").GetString()!);
        var exit=Assert.Single(Rows("world/dungeon_exits.json","exits"),r=>r.GetProperty("dungeon").GetInt32()==136);
        Assert.Equal(220467200,exit.GetProperty("bossRoom").GetInt32());
        Assert.Equal(220468224,exit.GetProperty("room").GetInt32());
    }
}
