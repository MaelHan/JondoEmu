using System.Linq;

namespace Jondo.Unity.Server.Managers
{
    /// <summary>The native skills and fullscreen documents of Incarnam's two telescopes.
    /// Skill/document IDs verified against the 3.6.10.11 client bundles.</summary>
    internal static class IncarnamViewpoints
    {
        internal sealed record View(int Skill, int Document);
        internal sealed record Scope(long Map, int Element, View[] Views);

        internal static readonly Scope[] All =
        {
            // Matu Vuh: Moon, Grobe, Sufokia, Astrub.
            new(154010374, 489417, new View[] { new(316, 438), new(314, 443), new(312, 441), new(311, 442) }),
            // Galilea: Saharach, Frigost, Sidimote.
            new(154010113, 489418, new View[] { new(315, 444), new(313, 440), new(310, 439) })
        };

        internal static Scope? For(long map, int element)
            => All.FirstOrDefault(scope => scope.Map == map && scope.Element == element);
    }
}
