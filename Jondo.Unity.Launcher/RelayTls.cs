using System.IO;
using System.Net.Security;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;

namespace Jondo.Unity.Launcher.Network;

internal static class RelayTls
{
    internal static SslClientAuthenticationOptions Options(string host) => new()
    {
        TargetHost = host,
        EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
        AllowRenegotiation = false,
        // No certificate callback or private trust store: the platform validates the
        // public certificate chain, its validity and the exact destination hostname.
    };

    internal static async Task<SslStream> AuthenticateAsync(Stream transport,
        SslClientAuthenticationOptions options, CancellationToken cancellationToken)
    {
        var tls = new SslStream(transport, leaveInnerStreamOpen: false);
        try
        {
            await tls.AuthenticateAsClientAsync(options, cancellationToken);
            return tls;
        }
        catch
        {
            await tls.DisposeAsync();
            throw;
        }
    }
}
