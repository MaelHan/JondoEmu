using System.Linq;
using System.Threading.Tasks;
using Jondo.Unity.Server;
using Jondo.Unity.Server.Handlers;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Tests.Economy;
using Jondo.Unity.World.Fights;
using Microsoft.Data.Sqlite;
using Xunit;
using QuestEngine=Jondo.Unity.Server.Managers.Quests;
namespace Jondo.Unity.Tests.Quests
{
    [Collection(AlmanaxTests.AlmanaxClock)]
    public sealed class TebesTutorialVictoryTests
    {
        private const long Character=8_900_102_619;
        private const long Platform=241438721, Arena=241438725;
        [Theory]
        [InlineData(3163)]
        [InlineData(3164)]
        [InlineData(3165)]
        [InlineData(3166)]
        [InlineData(3167)]
        [InlineData(3168)]
        public async Task Authentic_poutch_victory_cannot_leave_character_stuck_in_combat_instructions(int step)
        {
            QuestEngine.Load(); QuestEngine.ReloadContent(); DatabaseManager.EnsureProgressionTables();
            await using var pipe=await ClientPipe.OpenAsync(Character,Character,Arena);
            using var context=SessionContext.Push(pipe.Session);
            try
            {
                QuestEngine.LoadFrom(Character);
                var log=QuestEngine.Log!;
                log.Restore(2502,step,null,false);
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(Platform,2785),false);
                Assert.Equal(step,log.Run(2502)!.StepId);
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(Platform,2785,true),true);
                Assert.Equal(step,log.Run(2502)!.StepId);
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(Platform,799),true);
                Assert.Equal(step,log.Run(2502)!.StepId);
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(88082199,2785),true);
                Assert.Equal(step,log.Run(2502)!.StepId);
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(Platform,2785),true);
                Assert.Equal(3169,log.Run(2502)!.StepId);
                Assert.False(log.Finished(2502));
                await QuestWatcher.FightEndedAsync(pipe.Session,Fight(Platform,2785),true);
                Assert.Equal(3169,log.Run(2502)!.StepId);
            }
            finally
            {
                using var db=new SqliteConnection(DatabaseManager.WorldConnectionString); db.Open();
                using var cmd=db.CreateCommand();cmd.CommandText="DELETE FROM CharacterQuests WHERE CharacterId=$c; DELETE FROM CharacterItems WHERE CharacterId=$c; DELETE FROM CharacterAchievementCounters WHERE CharacterId=$c;";cmd.Parameters.AddWithValue("$c",Character);cmd.ExecuteNonQuery();
            }
        }
        private static FightInstance Fight(long map,int boss,bool soul=false)
        {
            var fight=new FightInstance(991619,map,Arena){RoleplayMapId=map,SoulStoneFight=soul};
            fight.AddPlayer(new Fighter{Id=Character,Level=1,MaxHP=55,CurrentHP=55});
            fight.AddMonster(new Fighter{Id=-1,TeamId=1,MonsterId=boss,GradeIndex=0,IsMonster=true,MaxHP=35,CurrentHP=0,Level=1});
            return fight;
        }
    }
}

