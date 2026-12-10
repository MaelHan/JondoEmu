using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Jondo.Unity.Launcher.Network
{
    /// <summary>
    /// Bridges the client's loopback endpoints to the selected server. An HTTPS server
    /// address uses authenticated TLS for the API, Zaap, chat and game connections.
    /// </summary>
    internal static class RemoteRelay
    {
        private static readonly object Gate = new object();
        private static readonly List<TcpListener> Listeners = new List<TcpListener>();
        private static CancellationTokenSource? _stop;
        private static string _identity = "";

        public static bool IsRunning
        {
            get { lock (Gate) return _stop != null; }
        }

        public static void Start(string host)
        {
            if (string.IsNullOrWhiteSpace(host))
                throw new ArgumentException("A remote server host is required.", nameof(host));
            var endpoint = ServerEndpoint.Parse(host);

            lock (Gate)
            {
                if (_stop != null)
                {
                    if (string.Equals(_identity, endpoint.Identity, StringComparison.OrdinalIgnoreCase)) return;
                    throw new InvalidOperationException("The remote relay is already running for another server transport.");
                }

                _identity = endpoint.Identity;
                _stop = new CancellationTokenSource();
                try
                {
                    foreach (var route in endpoint.RelayRoutes(OperatingSystem.IsWindows()))
                    {
                        var listener = new TcpListener(IPAddress.Loopback, route.LocalPort);
                        listener.Start();
                        Listeners.Add(listener);
                        _ = AcceptAsync(listener, endpoint, route, _stop.Token);
                    }
                }
                catch
                {
                    StopLocked();
                    throw;
                }
            }
        }

        public static void Stop()
        {
            lock (Gate) StopLocked();
        }

        private static void StopLocked()
        {
            _stop?.Cancel();
            foreach (var listener in Listeners)
            {
                try { listener.Stop(); } catch { }
            }
            Listeners.Clear();
            _stop?.Dispose();
            _stop = null;
            _identity = "";
        }

        private static async Task AcceptAsync(TcpListener listener, ServerEndpoint endpoint,
            ServerEndpoint.RelayRoute route, CancellationToken stop)
        {
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    var client = await listener.AcceptTcpClientAsync(stop);
                    _ = ForwardAsync(client, endpoint, route, stop);
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
                catch (ObjectDisposedException) when (stop.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    Program.LogDebug($"Remote relay accept on {route.LocalPort} failed: {ex.Message}");
                }
            }
        }

        private static async Task ForwardAsync(TcpClient local, ServerEndpoint endpoint,
            ServerEndpoint.RelayRoute route, CancellationToken stop)
        {
            using (local)
            using (var remote = new TcpClient())
            using (var connection = CancellationTokenSource.CreateLinkedTokenSource(stop))
            {
                Task? upload = null, download = null;
                try
                {
                    local.NoDelay = remote.NoDelay = true;
                    // A broken gateway must not leave a client socket pending indefinitely.
                    using var handshake = CancellationTokenSource.CreateLinkedTokenSource(stop);
                    handshake.CancelAfter(TimeSpan.FromSeconds(15));
                    await remote.ConnectAsync(endpoint.Host, route.RemotePort, handshake.Token);

                    using NetworkStream fromClient = local.GetStream();
                    using Stream fromServer = endpoint.UsesTls
                        ? await RelayTls.AuthenticateAsync(remote.GetStream(), RelayTls.Options(endpoint.Host), handshake.Token)
                        : remote.GetStream();
                    // Never forward a single application byte before TLS has authenticated.
                    upload = fromClient.CopyToAsync(fromServer, connection.Token);
                    download = fromServer.CopyToAsync(fromClient, connection.Token);

                    Task first = await Task.WhenAny(upload, download);
                    await first;
                    if (ReferenceEquals(first, upload))
                    {
                        if (fromServer is SslStream tls) await tls.ShutdownAsync().WaitAsync(stop);
                        else TryShutdownSend(remote);
                    }
                    else TryShutdownSend(local);
                    await Task.WhenAll(upload, download);
                }
                catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
                catch (Exception ex)
                {
                    Program.LogDebug($"Remote relay {endpoint.Host}:{route.RemotePort} failed: {ex.Message}");
                }
                finally
                {
                    connection.Cancel();
                    remote.Close();
                    local.Close();
                    // Observe both copy tasks even if one failed or the handshake was cancelled.
                    if (upload != null && download != null)
                        try { await Task.WhenAll(upload, download); } catch { }
                }
            }
        }

        private static void TryShutdownSend(TcpClient client)
        {
            try { client.Client.Shutdown(SocketShutdown.Send); } catch { }
        }
    }
}
