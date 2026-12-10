using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Jondo.Unity.Launcher.Network;
using Xunit;

namespace Jondo.Unity.Tests.Launcher;

public sealed class RemoteTransportTests
{
    [Theory]
    [InlineData("https://pts.example", "pts.example")]
    [InlineData("https://PTS.example:443/", "pts.example")]
    [InlineData(" https://pts.example/ ", "pts.example")]
    public void A_public_endpoint_uses_one_verified_https_authority(string address, string host)
    {
        var endpoint = ServerEndpoint.Parse(address);
        Assert.True(endpoint.UsesTls);
        Assert.Equal(host, endpoint.Host);
        Assert.Equal("https://" + host, endpoint.Identity);
        Assert.Equal("https://" + host + "/", endpoint.ApiBase.AbsoluteUri);
        var options = RelayTls.Options(endpoint.Host);
        Assert.Equal(host, options.TargetHost);
        Assert.Null(options.RemoteCertificateValidationCallback);
        Assert.Null(options.CertificateChainPolicy);
        Assert.Equal(SslProtocols.Tls12 | SslProtocols.Tls13, options.EnabledSslProtocols);
    }

    [Theory]
    [InlineData("http://pts.example")]
    [InlineData("https://pts.example:8888")]
    [InlineData("https://pts.example/api")]
    [InlineData("https://pts.example/?token=secret")]
    [InlineData("https://pts.example/#fragment")]
    [InlineData("https://user:secret@pts.example")]
    [InlineData("https:\\pts.example")]
    [InlineData("https:pts.example")]
    [InlineData("pts.example:8888")]
    [InlineData("pts.example/path")]
    [InlineData("pts.example\r\nX-Header: value")]
    public void An_invalid_secure_address_never_turns_into_a_plaintext_endpoint(string address)
        => Assert.Throws<ArgumentException>(() => ServerEndpoint.Parse(address));

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("localhost")]
    [InlineData("lan.example")]
    public void Existing_local_and_lan_profiles_keep_their_original_transport(string address)
    {
        var endpoint = ServerEndpoint.Parse(address);
        Assert.False(endpoint.UsesTls);
        Assert.Equal("http", endpoint.ApiBase.Scheme);
        Assert.Equal(8888, endpoint.ApiBase.Port);
        Assert.All(endpoint.RelayRoutes(true), route => Assert.Equal(route.LocalPort, route.RemotePort));
    }

    [Fact]
    public void Every_windows_game_channel_has_its_tls_gateway_port()
    {
        var routes = ServerEndpoint.Parse("https://pts.example").RelayRoutes(windows: true);
        Assert.Equal(new[] { 5555, 5556, 6337, 8888, 15881 }, routes.Select(route => route.LocalPort));
        Assert.Equal(new[] { 15555, 15556, 16337, 443, 15882 }, routes.Select(route => route.RemotePort));
        Assert.DoesNotContain(routes, route => route.LocalPort == route.RemotePort);
    }

    [Fact]
    public void Native_linux_keeps_the_existing_four_local_channels()
    {
        var routes = ServerEndpoint.Parse("https://pts.example").RelayRoutes(windows: false);
        Assert.Equal(new[] { 5555, 5556, 8888, 15881 }, routes.Select(route => route.LocalPort));
        Assert.Equal(new[] { 15555, 15556, 443, 15882 }, routes.Select(route => route.RemotePort));
    }

    [Fact]
    public async Task An_authenticated_tls_stream_carries_both_directions()
    {
        using var certificates = new TestCertificates(expired: false);
        await Exchange(certificates, trustRoot: true, host: "pts.test", accepted: true);
    }

    [Theory]
    [InlineData(false, "pts.test", false)]
    [InlineData(true, "wrong.test", false)]
    [InlineData(true, "pts.test", true)]
    public async Task An_untrusted_wrong_host_or_expired_certificate_blocks_the_connection(
        bool trustRoot, string host, bool expired)
    {
        using var certificates = new TestCertificates(expired);
        await Exchange(certificates, trustRoot, host, accepted: false);
    }

    [Fact]
    public async Task A_stalled_tls_handshake_can_be_cancelled()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var client = new TcpClient();
        await client.ConnectAsync((IPEndPoint)listener.LocalEndpoint);
        using var server = await listener.AcceptTcpClientAsync();
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(250));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            RelayTls.AuthenticateAsync(client.GetStream(), RelayTls.Options("pts.test"), cancel.Token));
    }

    [Fact]
    public async Task Control_requests_do_not_follow_a_redirect_to_another_transport()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var serve = Task.Run(async () =>
        {
            using var socket = await listener.AcceptTcpClientAsync(deadline.Token);
            using var stream = socket.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            while (!string.IsNullOrEmpty(await reader.ReadLineAsync(deadline.Token))) { }
            byte[] response = Encoding.ASCII.GetBytes("HTTP/1.1 302 Found\r\nLocation: http://127.0.0.1:1/plaintext\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(response, deadline.Token);
        }, deadline.Token);
        using var http = ControlClient.CreateHttpClient(TimeSpan.FromSeconds(3));
        using var response = await http.GetAsync("http://127.0.0.1:" + ((IPEndPoint)listener.LocalEndpoint).Port, deadline.Token);
        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        await serve;
    }

    private static async Task Exchange(TestCertificates certificates, bool trustRoot, string host, bool accepted)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int applicationBytes = 0;
        var serve = Task.Run(async () =>
        {
            using var socket = await listener.AcceptTcpClientAsync(deadline.Token);
            using var tls = new SslStream(socket.GetStream());
            try
            {
                await tls.AuthenticateAsServerAsync(new SslServerAuthenticationOptions
                {
                    ServerCertificate = certificates.Leaf,
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                }, deadline.Token);
                byte[] buffer = new byte[4];
                await tls.ReadExactlyAsync(buffer, deadline.Token);
                applicationBytes = buffer.Length;
                await tls.WriteAsync(buffer, deadline.Token);
            }
            catch (AuthenticationException) when (!accepted) { }
            catch (IOException) when (!accepted) { }
        }, deadline.Token);

        using (var client = new TcpClient())
        {
            await client.ConnectAsync((IPEndPoint)listener.LocalEndpoint, deadline.Token);
            var options = RelayTls.Options(host);
            if (trustRoot)
            {
                // Trust is scoped to this test handshake. No OS certificate store is modified,
                // and the production options retain the platform trust store unchanged.
                options.CertificateChainPolicy = new X509ChainPolicy
                {
                    TrustMode = X509ChainTrustMode.CustomRootTrust,
                    RevocationMode = X509RevocationMode.NoCheck,
                };
                options.CertificateChainPolicy.CustomTrustStore.Add(certificates.Root);
            }
            if (accepted)
            {
                using var tls = await RelayTls.AuthenticateAsync(client.GetStream(), options, deadline.Token);
                Assert.True(tls.IsAuthenticated && tls.IsEncrypted);
                await tls.WriteAsync("ping"u8.ToArray(), deadline.Token);
                byte[] reply = new byte[4];
                await tls.ReadExactlyAsync(reply, deadline.Token);
                Assert.Equal("ping", Encoding.ASCII.GetString(reply));
            }
            else
            {
                await Assert.ThrowsAsync<AuthenticationException>(() =>
                    RelayTls.AuthenticateAsync(client.GetStream(), options, deadline.Token));
            }
        }
        await serve;
        Assert.Equal(accepted ? 4 : 0, applicationBytes);
    }

    private sealed class TestCertificates : IDisposable
    {
        internal X509Certificate2 Root { get; }
        internal X509Certificate2 Leaf { get; }

        internal TestCertificates(bool expired)
        {
            using var rootKey = RSA.Create(2048);
            using var leafKey = RSA.Create(2048);
            var now = DateTimeOffset.UtcNow;
            var root = new CertificateRequest("CN=Jondo TLS test root", rootKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            root.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            root.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            Root = root.CreateSelfSigned(now.AddDays(-3), now.AddDays(2));
            var leaf = new CertificateRequest("CN=pts.test", leafKey, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var names = new SubjectAlternativeNameBuilder();
            names.AddDnsName("pts.test");
            leaf.CertificateExtensions.Add(names.Build());
            leaf.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
            leaf.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection
                { new Oid("1.3.6.1.5.5.7.3.1") }, true));
            using var signed = leaf.Create(Root, now.AddDays(-2), expired ? now.AddDays(-1) : now.AddDays(1), RandomNumberGenerator.GetBytes(16));
            using var withKey = signed.CopyWithPrivateKey(leafKey);
            // Schannel cannot serve TLS with an ephemeral private key. DefaultKeySet
            // creates a temporary key which is deleted when this certificate is disposed;
            // it does not add the test CA or leaf to a trusted certificate store.
            Leaf = X509CertificateLoader.LoadPkcs12(withKey.Export(X509ContentType.Pkcs12), null,
                X509KeyStorageFlags.DefaultKeySet);
        }

        public void Dispose() { Leaf.Dispose(); Root.Dispose(); }
    }
}
