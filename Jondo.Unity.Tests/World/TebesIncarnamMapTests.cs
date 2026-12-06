using System.Linq;
using Jondo.Unity.Server.Managers;
using Jondo.Unity.Server.Network;
using Jondo.Unity.Server;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Jondo.Unity.Tests.World
{
    [Collection("MapManager")]
    public sealed class TebesIncarnamMapTests
    {
        private const long Fields = 153878788;
        [Fact]
        public void Every_legacy_field_map_uses_its_native_client_subarea()
        {
            if (MapManager.GetMapInfo(Fields) == null) MapManager.Initialize();
            using var db = new SqliteConnection(DatabaseManager.WorldConnectionString + ";Mode=ReadOnly");
            db.Open();
            using var cmd = db.CreateCommand();
            cmd.CommandText = "SELECT p.MapId FROM MapPositions p JOIN MapTemplates t ON p.MapId=t.Id WHERE t.SubAreaId=444;";
            using var reader = cmd.ExecuteReader();
            int count=0;
            while(reader.Read())
            {
                long map=reader.GetInt64(0);
                Assert.Equal(444,MapManager.GetMapInfo(map)!.SubAreaId);
                Assert.Equal(444,DatabaseManager.SubAreaOfMap(map));
                count++;
            }
            Assert.Equal(21,count);
            Assert.Equal(450,MapManager.GetMapInfo(154010371)!.SubAreaId);
            Assert.Equal(445,MapManager.GetMapInfo(153879813)!.SubAreaId);
            Assert.DoesNotContain(MapManager.Maps.Values,m=>m.SubAreaId==20663);
        }

        [Theory]
        [InlineData(153878788L)]
        [InlineData(153878789L)]
        [InlineData(153356292L)]
        public void Field_map_snapshot_sends_the_native_subarea(long map)
        {
            if (MapManager.GetMapInfo(Fields) == null) MapManager.Initialize();
            var session=GameSession.SinSocket();
            using var ctx=SessionContext.Push(session);
            session.State.MapId=map;
            var snapshot=MapInformationMessages.Live.Snapshot(session,new DbCharacter {Id=8_900_102_621,Name="Fields-Qa",Level=4,Breed=7});
            Assert.Equal(map,snapshot.MapId);
            Assert.Equal(444,snapshot.SubareaId);
        }
    }
}

