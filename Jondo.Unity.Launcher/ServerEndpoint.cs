using System;
using System.Collections.Generic;

namespace Jondo.Unity.Launcher.Network;

/// <summary>The one server address used for API calls, mod downloads and game relays.</summary>
/// <remarks>
/// A bare host keeps the existing local/LAN transport. An explicit https://host selects
/// the authenticated public gateway for every channel; it never falls back to clear text.
/// </remarks>
internal sealed class ServerEndpoint
{
    private ServerEndpoint(string host, bool tls)
    {
        Host = host;
        UsesTls = tls;
        ApiBase = new UriBuilder(tls ? Uri.UriSchemeHttps : Uri.UriSchemeHttp,
            host, tls ? 443 : Contract.Puerto).Uri;
    }

    internal string Host { get; }
    internal bool UsesTls { get; }
    internal Uri ApiBase { get; }
    internal string Identity => ApiBase.GetLeftPart(UriPartial.Authority);

    internal static ServerEndpoint Parse(string address)
    {
        string value = (address ?? "").Trim();
        if (value.Length == 0) value = Contract.LocalIp;
        if (value.IndexOfAny(['\r', '\n', '\\']) >= 0)
            throw new ArgumentException("The server address contains invalid characters.", nameof(address));

        if (value.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps || uri.Port != 443
                || uri.UserInfo.Length != 0 || uri.AbsolutePath != "/"
                || uri.Query.Length != 0 || uri.Fragment.Length != 0
                || uri.HostNameType is UriHostNameType.Unknown or UriHostNameType.Basic)
                throw new ArgumentException("Use https://server-name without a path, credentials or a custom port.", nameof(address));
            return new ServerEndpoint(uri.IdnHost, tls: true);
        }

        // Do not reinterpret a misspelled URI, a host:port or a path as a LAN host.
        string host = value.StartsWith('[') && value.EndsWith(']') ? value[1..^1] : value;
        if (Uri.CheckHostName(host) == UriHostNameType.Unknown)
            throw new ArgumentException("Use a host/IP address or https://server-name.", nameof(address));
        return new ServerEndpoint(host, tls: false);
    }

    internal IReadOnlyList<RelayRoute> RelayRoutes(bool windows)
    {
        int[] ports = windows ? [5555, 5556, 6337, 8888, 15881] : [5555, 5556, 8888, 15881];
        var routes = new List<RelayRoute>(ports.Length);
        foreach (int port in ports)
            routes.Add(new RelayRoute(port, UsesTls ? TlsPort(port) : port));
        return routes;
    }

    private static int TlsPort(int localPort) => localPort switch
    {
        5555 => 15555,
        5556 => 15556,
        6337 => 16337,
        8888 => 443,
        15881 => 15882,
        _ => throw new ArgumentOutOfRangeException(nameof(localPort)),
    };

    internal readonly record struct RelayRoute(int LocalPort, int RemotePort);
}
