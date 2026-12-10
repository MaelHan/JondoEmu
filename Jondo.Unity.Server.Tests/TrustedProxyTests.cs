using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Jondo.Unity.Server.Network;
using Xunit;

namespace Jondo.Unity.Server.Tests;

public sealed class TrustedProxyTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    [Theory]
    [InlineData("PROXY TCP4 203.0.113.7 192.0.2.10 42100 15555\r\n", "203.0.113.7")]
    [InlineData("PROXY TCP6 2001:db8:0:0:0:0:0:7 2001:db8::10 42100 15555\r\n", "2001:db8::7")]
    public async Task Header_is_consumed_once_without_reading_coalesced_game_bytes(string header, string address)
    {
        byte[] payload = [3, 0x12, 0x01, 0x7f];
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(header).Concat(payload).ToArray());
        var parsed = await TrustedProxy.ReadHeaderAsync(stream, IPAddress.Loopback, Deadline);
        Assert.Equal(address, parsed.ToString());
        var remaining = new byte[payload.Length];
        await stream.ReadExactlyAsync(remaining);
        Assert.Equal(payload, remaining);
        Assert.Equal(stream.Length, stream.Position);
    }

    [Theory]
    [InlineData("GET / HTTP/1.1\r\n")]
    [InlineData("PROXY UNKNOWN\r\n")]
    [InlineData("PROXY TCP4 example.com 192.0.2.1 42 15555\r\n")]
    [InlineData("PROXY TCP4 2130706433 192.0.2.1 42 15555\r\n")]
    [InlineData("PROXY TCP4 127.00.0.1 192.0.2.1 42 15555\r\n")]
    [InlineData("PROXY TCP4 ::1 192.0.2.1 42 15555\r\n")]
    [InlineData("PROXY TCP6 ::1 192.0.2.1 42 15555\r\n")]
    [InlineData("PROXY TCP6 fe80::1%12 ::1 42 15555\r\n")]
    [InlineData("PROXY TCP4 0.0.0.0 192.0.2.1 42 15555\r\n")]
    [InlineData("PROXY TCP4 224.0.0.1 192.0.2.1 42 15555\r\n")]
    [InlineData("PROXY TCP4 203.0.113.7 192.0.2.1 0 15555\r\n")]
    [InlineData("PROXY TCP4 203.0.113.7 192.0.2.1 42 65536\r\n")]
    [InlineData("PROXY TCP4 203.0.113.7 192.0.2.1 42 15555 extra\r\n")]
    [InlineData("PROXY  TCP4 203.0.113.7 192.0.2.1 42 15555\r\n")]
    [InlineData("PROXY TCP4 203.0.113.7 192.0.2.1 42 15555\n")]
    [InlineData("PROXY TCP4 203.0.113.7 192.0.2.1 42 15555\rX\n")]
    [InlineData("PROXY TCP4 203.0.113.7 192.0.2.1 42 15555")]
    public async Task Malformed_or_missing_proxy_headers_are_rejected(string header)
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(header));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            TrustedProxy.ReadHeaderAsync(stream, IPAddress.Loopback, Deadline));
    }

    [Fact]
    public async Task Untrusted_socket_cannot_supply_a_proxy_identity()
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes(Header("127.0.0.1")));
        await Assert.ThrowsAsync<InvalidDataException>(() => TrustedProxy.ReadHeaderAsync(
            stream, IPAddress.Parse("203.0.113.20"), Deadline));
        Assert.Equal(0, stream.Position);
    }

    [Fact]
    public async Task Header_length_is_bounded_even_without_a_line_ending()
    {
        using var stream = new MemoryStream(Encoding.ASCII.GetBytes("PROXY " + new string('x', 10000)));
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            TrustedProxy.ReadHeaderAsync(stream, IPAddress.Loopback, Deadline));
        Assert.Equal(TrustedProxy.MaximumHeaderBytes, stream.Position);
    }

    [Fact]
    public async Task Fragmented_header_keeps_the_real_peer_and_preserves_payload()
    {
        using var pair = await Pair.Connect();
        Task prepare = TrustedProxy.PrepareAsync(pair.Server, true, Deadline);
        byte[] header = Encoding.ASCII.GetBytes(Header("198.51.100.29"));
        foreach (byte value in header)
            await pair.Client.GetStream().WriteAsync(new[] { value });
        byte[] payload = Encoding.ASCII.GetBytes("PROXY this is payload, not another identity");
        await pair.Client.GetStream().WriteAsync(payload);
        await prepare.WaitAsync(Deadline);
        Assert.True(TrustedProxy.IsForwarded(pair.Server.Client));
        Assert.Equal("198.51.100.29", ConnectionGuard.AddressOf(pair.Server.Client));
        byte[] received = new byte[payload.Length];
        await pair.Server.GetStream().ReadExactlyAsync(received).AsTask().WaitAsync(Deadline);
        Assert.Equal(payload, received);
        Assert.Equal("198.51.100.29", ConnectionGuard.AddressOf(pair.Server.Client));
    }

    [Fact]
    public async Task Silent_proxy_peer_times_out_and_caller_cancellation_is_preserved()
    {
        using var pair = await Pair.Connect();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            TrustedProxy.PrepareAsync(pair.Server, true, TimeSpan.FromMilliseconds(75)).WaitAsync(Deadline));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            TrustedProxy.PrepareAsync(pair.Server, true, Deadline, cancellation.Token));
        Assert.False(TrustedProxy.IsForwarded(pair.Server.Client));
    }

    [Fact]
    public async Task Local_mode_does_not_consume_bytes_or_trust_a_proxy_header()
    {
        using var pair = await Pair.Connect();
        byte[] payload = Encoding.ASCII.GetBytes(Header("198.51.100.29"));
        await pair.Client.GetStream().WriteAsync(payload);
        await TrustedProxy.PrepareAsync(pair.Server, false, Deadline);
        Assert.False(TrustedProxy.IsForwarded(pair.Server.Client));
        Assert.Equal("127.0.0.1", ConnectionGuard.AddressOf(pair.Server.Client));
        byte[] received = new byte[payload.Length];
        await pair.Server.GetStream().ReadExactlyAsync(received).AsTask().WaitAsync(Deadline);
        Assert.Equal(payload, received);
    }

    [Fact]
    public async Task Internal_clients_send_an_explicit_header_before_their_game_payload()
    {
        using var pair = await Pair.Connect();
        Task prepare = TrustedProxy.PrepareAsync(pair.Server, true, Deadline);
        await TrustedProxy.WriteLocalClientHeaderAsync(pair.Client, true);
        byte[] payload = [2, 0x10, 0x7f];
        await pair.Client.GetStream().WriteAsync(payload);
        await prepare.WaitAsync(Deadline);
        Assert.True(TrustedProxy.IsForwarded(pair.Server.Client));
        Assert.Equal("127.0.0.1", ConnectionGuard.AddressOf(pair.Server.Client));
        byte[] received = new byte[payload.Length];
        await pair.Server.GetStream().ReadExactlyAsync(received).AsTask().WaitAsync(Deadline);
        Assert.Equal(payload, received);
    }

    [Fact]
    public async Task Internal_clients_keep_the_original_protocol_when_gateway_mode_is_off()
    {
        using var pair = await Pair.Connect();
        await TrustedProxy.WriteLocalClientHeaderAsync(pair.Client, false);
        byte[] payload = [2, 0x10, 0x7f];
        await pair.Client.GetStream().WriteAsync(payload);
        byte[] received = new byte[payload.Length];
        await pair.Server.GetStream().ReadExactlyAsync(received).AsTask().WaitAsync(Deadline);
        Assert.Equal(payload, received);
    }

    [Theory]
    [InlineData("198.18.199.70")]
    [InlineData("127.0.0.1")]
    public async Task Forwarded_connections_share_the_correct_quota_and_never_get_loopback_exemption(string address)
    {
        var pairs = new List<Pair>();
        var places = new List<IDisposable>();
        try
        {
            for (int i = 0; i <= ConnectionGuard.PendingPerAddress; i++)
            {
                var pair = await Pair.Forwarded(address);
                pairs.Add(pair);
                var place = ConnectionGuard.Enter(pair.Server.Client);
                if (i < ConnectionGuard.PendingPerAddress)
                {
                    Assert.NotNull(place);
                    places.Add(place!);
                }
                else Assert.Null(place);
            }
            Assert.False(ConnectionGuard.MayOpenSession(address, allowLocalExemption: false));
            using var other = await Pair.Forwarded("198.18.199.71");
            using var separateQuota = ConnectionGuard.Enter(other.Server.Client);
            Assert.NotNull(separateQuota);
            using var local = await Pair.Connect();
            using var localExemption = ConnectionGuard.Enter(local.Server.Client);
            Assert.NotNull(localExemption); // Actual local development remains exempt.
        }
        finally
        {
            foreach (var place in places) place.Dispose();
            foreach (var pair in pairs) pair.Dispose();
        }
        Assert.True(ConnectionGuard.MayOpenSession(address, allowLocalExemption: false));
    }

    [Fact]
    public async Task Forwarded_loopback_identity_still_has_an_authentication_deadline()
    {
        using var pair = await Pair.Forwarded("127.0.0.1");
        ConnectionGuard.CloseUnless(pair.Server.Client, TimeSpan.FromMilliseconds(75), () => false, "test timeout");
        byte[] one = new byte[1];
        int read = await pair.Client.GetStream().ReadAsync(one).AsTask().WaitAsync(Deadline);
        Assert.Equal(0, read);
    }

    [Fact]
    public void Http_headers_are_ignored_without_explicit_gateway_mode()
    {
        Assert.Equal("203.0.113.9", TrustedProxy.HttpClientAddress(IPAddress.Parse("203.0.113.9"),
            ["127.0.0.1"], false));
        Assert.Equal("127.0.0.1", TrustedProxy.HttpClientAddress(IPAddress.Loopback, ["not an IP"], false));
    }

    [Fact]
    public void Gateway_http_requires_one_literal_address_from_a_loopback_transport()
    {
        Assert.Equal("203.0.113.9", TrustedProxy.HttpClientAddress(IPAddress.Loopback, ["203.0.113.9"], true));
        Assert.Equal("203.0.113.9", TrustedProxy.HttpClientAddress(IPAddress.IPv6Loopback, ["::ffff:203.0.113.9"], true));
        Assert.Equal("203.0.113.9", TrustedProxy.HttpClientAddress(IPAddress.Parse("::ffff:127.0.0.1"), ["203.0.113.9"], true));
        Assert.Throws<InvalidDataException>(() => TrustedProxy.HttpClientAddress(IPAddress.Parse("203.0.113.10"), ["203.0.113.9"], true));
        Assert.Throws<InvalidDataException>(() => TrustedProxy.HttpClientAddress(IPAddress.Loopback, null, true));
        Assert.Throws<InvalidDataException>(() => TrustedProxy.HttpClientAddress(IPAddress.Loopback, [], true));
        Assert.Throws<InvalidDataException>(() => TrustedProxy.HttpClientAddress(IPAddress.Loopback, ["203.0.113.9", "127.0.0.1"], true));
    }

    [Theory]
    [InlineData("203.0.113.9, 127.0.0.1")]
    [InlineData("localhost")]
    [InlineData("https://203.0.113.9")]
    [InlineData("[::1]")]
    [InlineData("::1%1")]
    [InlineData("127.0.0.01")]
    [InlineData(" 203.0.113.9")]
    [InlineData("203.0.113.9\r\nX-Test: 1")]
    [InlineData("0.0.0.0")]
    [InlineData("::ffff:0.0.0.0")]
    [InlineData("::ffff:224.0.0.1")]
    public void Invalid_forwarded_http_values_are_rejected(string value)
        => Assert.Throws<InvalidDataException>(() => TrustedProxy.HttpClientAddress(IPAddress.Loopback, [value], true));

    [Fact]
    public void Gateway_cannot_be_enabled_with_public_backend_binding()
    {
        Assert.Throws<InvalidOperationException>(() => ServerBinding.Validate(true, true));
        ServerBinding.Validate(false, true);
        ServerBinding.Validate(false, false);
        ServerBinding.Validate(true, false);
    }

    [Theory]
    [InlineData("apagar")]
    [InlineData("rol")]
    [InlineData("registro")]
    [InlineData("invocar")]
    [InlineData("personaje")]
    public void Loopback_http_address_never_authorizes_an_administration_request(string route)
    {
        var reply = ControlApi.Responder("/api/" + route, "POST", "{}", "127.0.0.1");
        Assert.NotNull(reply);
        Assert.Equal(401, reply!.Value.Codigo);
    }

    [Fact]
    public void Status_response_advertises_gateway_support_as_a_boolean()
    {
        var reply = ControlApi.Responder("/api/estado", "POST", "{}");
        Assert.Equal(200, reply!.Value.Codigo);
        using var json = JsonDocument.Parse(reply.Value.Json);
        Assert.True(json.RootElement.TryGetProperty("publicGateway", out var gateway));
        Assert.True(gateway.ValueKind is JsonValueKind.True or JsonValueKind.False);
    }

    private static string Header(string address) => $"PROXY TCP4 {address} 192.0.2.10 42100 15555\r\n";

    private sealed class Pair(TcpClient client, TcpClient server) : IDisposable
    {
        public TcpClient Client { get; } = client;
        public TcpClient Server { get; } = server;

        public static async Task<Pair> Connect()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var client = new TcpClient(AddressFamily.InterNetwork) { NoDelay = true };
            try
            {
                await client.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)listener.LocalEndpoint).Port).WaitAsync(Deadline);
                var server = await listener.AcceptTcpClientAsync().WaitAsync(Deadline);
                server.NoDelay = true;
                return new Pair(client, server);
            }
            catch { client.Dispose(); throw; }
        }

        public static async Task<Pair> Forwarded(string address)
        {
            var pair = await Connect();
            try
            {
                await pair.Client.GetStream().WriteAsync(Encoding.ASCII.GetBytes(Header(address)));
                await TrustedProxy.PrepareAsync(pair.Server, true, Deadline).WaitAsync(Deadline);
                return pair;
            }
            catch { pair.Dispose(); throw; }
        }

        public void Dispose() { Client.Dispose(); Server.Dispose(); }
    }
}
