using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Jondo.Unity.Server.Network;

/// <summary>
/// The explicitly configured loopback gateway supplies the original peer before
/// any game bytes. It is never inferred merely because a socket is local.
/// </summary>
internal static class TrustedProxy
{
    internal const int MaximumHeaderBytes = 108;
    internal static readonly TimeSpan HeaderTimeout = TimeSpan.FromSeconds(3);
    private static readonly byte[] Prefix = Encoding.ASCII.GetBytes("PROXY ");
    private sealed record ForwardedPeer(string Address);
    private static readonly ConditionalWeakTable<Socket, ForwardedPeer> Peers = new();

    internal static Task PrepareAsync(TcpClient client, CancellationToken cancellation = default)
        => PrepareAsync(client, ServerBinding.TrustedGateway, HeaderTimeout, cancellation);

    internal static async Task PrepareAsync(TcpClient client, bool gatewayEnabled, TimeSpan timeout,
        CancellationToken cancellation = default)
    {
        if (!gatewayEnabled) return;
        var actual = (client.Client.RemoteEndPoint as IPEndPoint)?.Address
            ?? throw new InvalidDataException("Gateway connection has no peer address.");
        var address = await ReadHeaderAsync(client.GetStream(), actual, timeout, cancellation);
        // A connection gets one identity. A second PROXY-looking payload is game
        // data, never another opportunity to replace the already verified peer.
        Peers.Add(client.Client, new ForwardedPeer(Canonical(address)));
    }

    internal static bool IsForwarded(Socket? socket)
        => socket != null && Peers.TryGetValue(socket, out _);

    internal static Task WriteLocalClientHeaderAsync(TcpClient client, CancellationToken cancellation = default)
        => WriteLocalClientHeaderAsync(client, ServerBinding.TrustedGateway, cancellation);

    /// <summary>Internal simulated/headless clients use the same strict gateway contract.</summary>
    internal static async Task WriteLocalClientHeaderAsync(TcpClient client, bool gatewayEnabled,
        CancellationToken cancellation = default)
    {
        if (!gatewayEnabled) return;
        if (client.Client.LocalEndPoint is not IPEndPoint local
            || client.Client.RemoteEndPoint is not IPEndPoint remote
            || !IsLoopback(local.Address) || !IsLoopback(remote.Address))
            throw new InvalidDataException("Internal PROXY headers are only for a connected loopback client.");
        var source = Normalize(local.Address);
        var destination = Normalize(remote.Address);
        if (source.AddressFamily != destination.AddressFamily)
            throw new InvalidDataException("Internal PROXY address families differ.");
        string family = source.AddressFamily == AddressFamily.InterNetwork ? "TCP4" : "TCP6";
        string header = $"PROXY {family} {source} {destination} {local.Port} {remote.Port}\r\n";
        await client.GetStream().WriteAsync(Encoding.ASCII.GetBytes(header), cancellation);
    }

    internal static string AddressOf(Socket? socket)
    {
        if (socket != null && Peers.TryGetValue(socket, out var peer)) return peer.Address;
        try
        {
            return socket?.RemoteEndPoint is IPEndPoint endpoint ? Canonical(endpoint.Address) : "";
        }
        catch (Exception) { return ""; }
    }

    internal static async Task<IPAddress> ReadHeaderAsync(Stream stream, IPAddress actualPeer,
        TimeSpan timeout, CancellationToken cancellation = default)
    {
        if (!IsLoopback(actualPeer))
            throw new InvalidDataException("PROXY headers are accepted only from the configured loopback gateway.");
        if (timeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeout));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(timeout);
        byte[] buffer = new byte[MaximumHeaderBytes];
        for (int count = 0; count < buffer.Length; count++)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(count, 1), deadline.Token);
            if (read == 0) throw new InvalidDataException("Incomplete PROXY header.");
            byte value = buffer[count];
            if (count < Prefix.Length && value != Prefix[count])
                throw new InvalidDataException("Gateway mode requires a PROXY v1 header before the payload.");
            if (value == (byte)'\n')
            {
                if (count == 0 || buffer[count - 1] != (byte)'\r')
                    throw new InvalidDataException("PROXY header must end with CRLF.");
                return ParseHeader(Encoding.ASCII.GetString(buffer, 0, count - 1));
            }
            if (value != (byte)'\r' && (value < 32 || value > 126))
                throw new InvalidDataException("PROXY header must contain printable ASCII.");
            if (count > 0 && buffer[count - 1] == (byte)'\r')
                throw new InvalidDataException("Invalid PROXY line ending.");
        }
        throw new InvalidDataException("PROXY header exceeds its size limit.");
    }

    internal static IPAddress ParseHeader(string header)
    {
        string[] parts = header.Split(' ');
        if (parts.Length != 6 || parts[0] != "PROXY" || parts[1] is not ("TCP4" or "TCP6"))
            throw new InvalidDataException("Expected a PROXY TCP4/TCP6 header.");
        var source = LiteralAddress(parts[2]);
        var destination = LiteralAddress(parts[3]);
        var family = parts[1] == "TCP4" ? AddressFamily.InterNetwork : AddressFamily.InterNetworkV6;
        if (source.AddressFamily != family || destination.AddressFamily != family
            || !ushort.TryParse(parts[4], NumberStyles.None, CultureInfo.InvariantCulture, out ushort sourcePort)
            || !ushort.TryParse(parts[5], NumberStyles.None, CultureInfo.InvariantCulture, out ushort destinationPort)
            || sourcePort == 0 || destinationPort == 0)
            throw new InvalidDataException("Invalid PROXY address family or port.");
        ValidateSource(source);
        return source;
    }

    internal static string HttpClientAddress(IPAddress? actualPeer, string[]? realIpHeaders, bool gatewayEnabled)
    {
        if (actualPeer == null) throw new InvalidDataException("HTTP request has no peer address.");
        if (!gatewayEnabled) return Canonical(actualPeer); // Never trust a forwarded header by default.
        if (!IsLoopback(actualPeer))
            throw new InvalidDataException("Forwarded HTTP addresses require the configured loopback gateway.");
        if (realIpHeaders is not { Length: 1 } || string.IsNullOrWhiteSpace(realIpHeaders[0]))
            throw new InvalidDataException("Gateway HTTP request requires one X-Real-IP header.");
        var address = LiteralAddress(realIpHeaders[0]);
        ValidateSource(address);
        return Canonical(address);
    }

    private static IPAddress LiteralAddress(string value)
    {
        // No host names, scopes, bracketed URLs, comma-separated forwarding chains
        // or permissive legacy IPv4 integer/hex notation. There is no DNS lookup.
        if (value.Length == 0 || value != value.Trim() || value.IndexOfAny(['%', '[', ']', ',', ' ', '\t', '\r', '\n']) >= 0
            || !IPAddress.TryParse(value, out var address))
            throw new InvalidDataException("Expected a single literal IP address.");
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            string[] octets = value.Split('.');
            if (octets.Length != 4) throw new InvalidDataException("Expected dotted IPv4.");
            foreach (string octet in octets)
                if (!byte.TryParse(octet, NumberStyles.None, CultureInfo.InvariantCulture, out _)
                    || (octet.Length > 1 && octet[0] == '0'))
                    throw new InvalidDataException("Invalid dotted IPv4.");
        }
        return address;
    }

    private static string Canonical(IPAddress address)
        => Normalize(address).ToString();

    private static IPAddress Normalize(IPAddress address)
        => address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;

    private static bool IsLoopback(IPAddress address) => IPAddress.IsLoopback(Normalize(address));

    private static void ValidateSource(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
        if (address.Equals(IPAddress.Any) || address.Equals(IPAddress.IPv6Any) || address.IsIPv6Multicast
            || (address.AddressFamily == AddressFamily.InterNetwork && address.GetAddressBytes()[0] >= 224))
            throw new InvalidDataException("Invalid forwarded source address.");
    }
}
