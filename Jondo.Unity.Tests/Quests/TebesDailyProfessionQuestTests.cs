
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Launcher;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine=Jondo.Unity.Server.Managers.Quests;
namespace Jondo.Unity.Tests.Quests
{
    [Collection(AlmanaxTests.AlmanaxClock)]
    public sealed class TebesDailyProfessionQuestTests
    {
        private const long Character=8_900_102_615;
        private static void Prepare()
        {
            QuestEngine.Load();
            QuestEngine.ReloadContent();
            DatabaseManager.EnsureProgressionTables();
            Npcs.Initialize();
            HarvestDrops.Forget();
            Clean();
        }
        [Theory]
        [InlineData(943,28,1598,91751943L,12013,13497,11917,13509,533,13288,15,88082705L)]
        [InlineData(944,2,1598,91751943L,12014,13499,11917,13509,476,13290,15,88081666L)]
        [InlineData(945,24,1598,91751943L,12015,13501,11917,13509,442,13289,10,33818112L)]
        [InlineData(946,26,1598,91751943L,12016,13503,11917,13509,395,13292,15,88080651L)]
        [InlineData(947,36,1598,91751943L,12017,13505,11917,13509,1757,13291,10,88081920L)]
        [InlineData(948,41,1598,91751943L,12018,13507,11917,13509,0,13293,10,88081666L)]
        [InlineData(530,28,1277,54531091L,7694,7710,7694,7724,11109,13107,15,54167895L)]
        [InlineData(531,26,1260,54531089L,7733,7726,7733,7727,11102,13108,10,54167895L)]
        [InlineData(532,36,1245,54531103L,7735,7729,7735,7730,11106,13109,10,54167895L)]
        [InlineData(533,24,1249,54535193L,7737,7732,7737,7733,11110,13110,10,54167895L)]
        [InlineData(534,41,1278,54531101L,8138,8127,8138,8128,0,13112,10,54167895L)]
        [InlineData(535,2,1242,54171937L,7739,7735,7739,7736,11107,13111,10,54167895L)]
        public async Task Contract_requires_profession_and_real_items_then_pays_once(int q,int job,int npc,long map,int message,int accept,int deliverMessage,int deliver,int resource,int item,int count,long field)
        {
            Prepare();
            var old=Almanax.Clock;
            var oldQuestClock=Jondo.Unity.World.Quests.QuestLog.Clock;
            var date=new DateTime(2026,12,16,12,0,0);
            Almanax.Clock=()=>date;
            Jondo.Unity.World.Quests.QuestLog.Clock=()=>date;
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,map);
            try
            {
                using var context=SessionContext.Push(pipe.Session);
                pipe.Session.State.CharacterLevel=200;
                QuestEngine.LoadFrom(Character);
                var log=QuestEngine.Log!;
                pipe.Session.State.Jobs[job]=new JobExperience.Progress{JobId=job,Experience=JobExperience.Floor(q<600?199:39)};
                Assert.False(QuestEngine.MayTake(q));
                pipe.Session.State.Jobs[job]=new JobExperience.Progress{JobId=job,Experience=JobExperience.Floor(q<600?200:40)};
                Assert.True(QuestEngine.MayTake(q));
                await Reply(pipe,npc,map,message,accept);
                Assert.True(log.Active(q));
                if(q<600)Assert.True(log.Active(1268));
                await Reply(pipe,npc,map,deliverMessage,deliver);
                Assert.True(log.Active(q));
                if(resource!=0)
                {
                    if(q>=943)
                    {
                        await HarvestDrops.OnGatheredAsync(pipe.ToClient,resource,66061312L);
                        Assert.Equal(0,Equipment.HowMany(item));
                    }
                    for(int i=0;i<count+2;i++)await HarvestDrops.OnGatheredAsync(pipe.ToClient,resource,field);
                    Assert.Equal(count,Equipment.HowMany(item));
                }
                else
                {
                    long uid=DatabaseManager.NextItemUid();
                    Assert.True(DatabaseManager.InsertCharacterItem(uid,Character,item,count,Equipment.Bag,""));
                    Equipment.Add(uid,item,count,Equipment.Bag,"");
                }
                await Reply(pipe,npc,map,deliverMessage,deliver);
                Assert.True(log.Finished(q));
                Assert.Equal(0,Equipment.HowMany(item));
                if(q<600)Assert.True(log.Finished(1268));
                Assert.False(QuestEngine.MayTake(q));
                date=date.AddDays(1);
                Assert.True(QuestEngine.MayTake(q));
            }
            finally{Almanax.Clock=old;Jondo.Unity.World.Quests.QuestLog.Clock=oldQuestClock;Clean();}
        }
        private static async Task Reply(ClientPipe pipe,int npc,long map,int msg,int reply)
        {
            pipe.Session.State.MapId=map;
            pipe.Session.State.OpenDialogueNpcId=npc;
            pipe.Session.State.OpenDialogueMapId=map;
            pipe.Session.State.OpenDialogueMessage=msg;
            await NpcHandler.ReplyAsync(pipe.Session,new(reply));
        }
        private static void Clean()
        {
            using var db=new SqliteConnection(DatabaseManager.WorldConnectionString);
            db.Open();
            using var cmd=db.CreateCommand();
            cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c;";
            cmd.Parameters.AddWithValue("$c",Character);
            cmd.ExecuteNonQuery();
        }
    }
}

