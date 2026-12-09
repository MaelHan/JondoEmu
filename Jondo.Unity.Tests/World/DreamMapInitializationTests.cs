using System;
using System.Linq;
using System.Reflection;
using Jondo.Unity.Server.Managers;
using Xunit;

namespace Jondo.Unity.Tests.World
{
    // This test temporarily restores startup's empty publication. Other collections must not
    // observe that artificial state; all original tables and caches are restored in finally.
    [CollectionDefinition("Dream map initialization", DisableParallelization = true)]
    public class DreamMapInitializationCollection { }

    [Collection("Dream map initialization")]
    public class DreamMapInitializationTests
    {
        [Fact]
        public void Requests_before_interactives_load_do_not_hide_rooms_after_publication()
        {
            const long favor = 237787188, fountain = 237783053, final = 237785140;
            var flags = BindingFlags.Static | BindingFlags.NonPublic;
            var published = typeof(Interactives).GetField("_published", flags)!;
            var fields = new[]
            {
                "_mapasDelSueno", "_mapasDeSala", "_mapasDeFuente", "_mapasDeFinal", "_mapasDeFavor"
            }.Select(name => typeof(Dreams).GetField(name, flags)!).ToArray();
            object originalTables = published.GetValue(null)!;
            var originalCaches = fields.Select(field => field.GetValue(null)).ToArray();
            try
            {
                Interactives.Initialize();
                object complete = published.GetValue(null)!;
                published.SetValue(null, Activator.CreateInstance(complete.GetType(), nonPublic: true));
                foreach (var field in fields) field.SetValue(null, null);

                // Early fight/session callers can ask repeatedly before the first publication.
                for (int i = 0; i < 3; i++)
                {
                    Assert.True(Dreams.IsDreamMap(Dreams.MapaDeEntrada));
                    Assert.False(Dreams.IsDreamMap(favor));
                    Assert.False(Dreams.IsDreamMap(fountain));
                    Assert.False(Dreams.IsDreamMap(final));
                    Assert.Empty(Dreams.MapasDeFavor());
                    Assert.Equal(new[] { Dreams.MapaDeEntrada }, Dreams.TodosLosMapasDeSala().ToArray());
                }

                // Publish the real tables exactly as Initialize does, with no delay or race.
                published.SetValue(null, complete);
                var rooms = Dreams.TodosLosMapasDeSala().ToHashSet();
                Assert.Equal(100, rooms.Count); // 90 fights, 5 fountains, 3 finals, 1 favour, 1 entrance.
                Assert.All(rooms, map => Assert.True(Dreams.IsDreamMap(map), $"Dream map {map} was lost."));
                Assert.True(Dreams.IsDreamMap(favor));
                Assert.True(Dreams.IsDreamMap(fountain));
                Assert.True(Dreams.IsDreamMap(final));
                Assert.False(Dreams.IsDreamMap(189531140)); // Astrub remains a normal map.
                Assert.Equal(new[] { favor }, Dreams.MapasDeFavor());
            }
            finally
            {
                published.SetValue(null, originalTables);
                for (int i = 0; i < fields.Length; i++) fields[i].SetValue(null, originalCaches[i]);
            }
        }
    }
}
