using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using MelonLoader;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace JondoFix
{
    /// <summary>
    /// Pointer and keyboard for the test harness (tools/JondoPlay), fed from inside the client.
    ///
    /// The harness plays several clients at once while the person at the computer keeps working,
    /// so it can neither move the real pointer nor bring a window forward. Windows' own posted
    /// messages do not reach the game: Unity's Input System reads its devices natively and
    /// ignores them. What does reach it is what the Input System itself is handed, so this
    /// class adds a mouse and a keyboard of its own, makes them the current ones, switches the
    /// real ones off (whatever the person types elsewhere must not land in a test client) and
    /// queues state events on them, exactly as the native backend would.
    ///
    /// It only wakes up when the client was started with JONDO_INPUT_PORT: a local port the
    /// harness talks to, one line per command, one line back when it has been played.
    /// Without that variable nothing here runs and the client behaves as always.
    /// </summary>
    internal static class TestInput
    {
        private sealed class Request
        {
            public string Line;
            public string Reply = "error: not run";
            public readonly ManualResetEventSlim Done = new ManualResetEventSlim(false);
        }

        /// <summary>One thing to do on the main thread, and how many frames to let pass after it.</summary>
        private readonly struct Step
        {
            public readonly Action Run;
            public readonly int Frames;
            public Step(Action run, int frames) { Run = run; Frames = frames; }
        }

        private static readonly ConcurrentQueue<Request> Incoming = new ConcurrentQueue<Request>();
        private static readonly Queue<Step> Steps = new Queue<Step>();
        private static MelonLogger.Instance _log;
        private static int _port;
        private static int _waitFrames;
        private static float _nextDeviceCheck;
        private static bool _wasFocused;

        private static Mouse _mouse;
        private static Keyboard _keyboard;
        private static Vector2 _position;
        private static ushort _buttons;
        private static ushort _clickCount;
        private static float _lastPress;
        private static readonly HashSet<int> _keysDown = new HashSet<int>();

        public static bool Active => _port > 0;

        public static void Start(MelonLogger.Instance log)
        {
            _log = log;
            if (!int.TryParse(Environment.GetEnvironmentVariable("JONDO_INPUT_PORT"), out _port) || _port <= 0 || _port > 65535)
            {
                _port = 0;
                return;
            }
            var thread = new Thread(Listen) { IsBackground = true, Name = "JondoTestInput" };
            thread.Start();
            log.Msg($"[JondoFix] Test input listening on 127.0.0.1:{_port}");
        }

        private static void Listen()
        {
            TcpListener listener;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, _port);
                listener.Start();
            }
            catch (Exception ex)
            {
                _log.Error($"[JondoFix] Test input could not listen on {_port}: {ex.Message}");
                return;
            }
            while (true)
            {
                TcpClient client;
                try { client = listener.AcceptTcpClient(); }
                catch (Exception) { continue; }
                new Thread(() => Serve(client)) { IsBackground = true }.Start();
            }
        }

        private static void Serve(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, new UTF8Encoding(false)))
            using (var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" })
            {
                try
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.Trim().Length == 0) continue;
                        var request = new Request { Line = line };
                        Incoming.Enqueue(request);
                        writer.WriteLine(request.Done.Wait(20000) ? request.Reply : "error: the client did not play it in time");
                    }
                }
                catch (Exception) { }
            }
        }

        /// <summary>From the mod's OnUpdate, on the main thread: devices kept ready, commands played frame by frame.</summary>
        public static void Tick()
        {
            if (_port == 0) return;
            try { KeepDevices(); }
            catch (Exception ex) { _log.Warning($"[JondoFix] Test input devices: {ex.Message}"); }

            while (Incoming.TryDequeue(out var request)) Plan(request);

            if (_waitFrames > 0) { _waitFrames--; return; }
            while (Steps.Count > 0)
            {
                var step = Steps.Dequeue();
                try { step.Run(); }
                catch (Exception ex) { _log.Warning($"[JondoFix] Test input step: {ex.Message}"); }
                if (step.Frames > 0) { _waitFrames = step.Frames - 1; return; }
            }
        }

        /// <summary>
        /// The harness's own mouse and keyboard, current, and the real ones off. Looked at again
        /// every few seconds: a device plugged in later, or the system's mouse coming back after
        /// a focus change, is switched off too.
        /// </summary>
        private static void KeepDevices()
        {
            // The person brought this client forward to use it: their mouse and keyboard work in
            // it at once, and go off again when they leave it, so that what they type elsewhere
            // does not land here. The harness never activates a client, so focus is theirs.
            bool focused = QaFocusState.IsFocused(Application.isFocused) && Environment.GetEnvironmentVariable("JONDO_TEST_EXCLUSIVE_INPUT") != "1";
            bool focusChanged = focused != _wasFocused;
            _wasFocused = focused;
            if (_mouse != null && !focusChanged && Time.unscaledTime < _nextDeviceCheck) return;
            _nextDeviceCheck = Time.unscaledTime + 3f;

            var settings = InputSystem.settings;
            if (settings != null && settings.backgroundBehavior != InputSettings.BackgroundBehavior.IgnoreFocus)
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;

            if (_mouse == null)
            {
                _mouse = InputSystem.AddDevice("Mouse", "JondoTestMouse", null).Cast<Mouse>();
                _keyboard = InputSystem.AddDevice("Keyboard", "JondoTestKeyboard", null).Cast<Keyboard>();
                _position = new Vector2(Screen.width / 2f, Screen.height / 2f);
                _log.Msg($"[JondoFix] Test input devices added: mouse {_mouse.deviceId}, keyboard {_keyboard.deviceId}");
            }

            var devices = InputSystem.devices;
            for (int i = 0; i < devices.Count; i++)
            {
                var device = devices[i];
                if (device == null || device.deviceId == _mouse.deviceId || device.deviceId == _keyboard.deviceId) continue;
                bool pointer = device.TryCast<Pointer>() != null, keys = device.TryCast<Keyboard>() != null;
                if (!pointer && !keys) continue;
                if (focused && !device.enabled)
                {
                    InputSystem.EnableDevice(device);
                    _log.Msg($"[JondoFix] Test input: real device {device.name} on (the client is in use)");
                }
                else if (!focused && device.enabled)
                {
                    InputSystem.DisableDevice(device, false);
                    _log.Msg($"[JondoFix] Test input: real device {device.name} switched off");
                }
            }
            if (focused) return;
            if (Mouse.current == null || Mouse.current.deviceId != _mouse.deviceId) _mouse.MakeCurrent();
            if (Keyboard.current == null || Keyboard.current.deviceId != _keyboard.deviceId) _keyboard.MakeCurrent();
        }

        private static void Then(Action run, int frames = 0) => Steps.Enqueue(new Step(run, frames));

        private static void Reply(Request request, string text) => Then(() => { request.Reply = text; request.Done.Set(); });

        /// <summary>A command turned into steps. Coordinates are the window's: (0, 0) top left, in pixels.</summary>
        private static void Plan(Request request)
        {
            string[] words = request.Line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            string verb = words[0].ToLowerInvariant();
            int Int(int index, int otherwise = 0) => index < words.Length && int.TryParse(words[index], out int v) ? v : otherwise;
            bool right = Array.Exists(words, w => w.Equals("right", StringComparison.OrdinalIgnoreCase));
            if (verb != "ping" && verb != "ui" && verb != "find" && verb != "pick" && verb != "shot" && verb != "inputstate"
                && Environment.GetEnvironmentVariable("JONDO_TEST_EXCLUSIVE_INPUT") != "1"
                && QaFocusState.IsFocused(Application.isFocused))
            {
                request.Reply = "error: QA client is foreground or its focus is unknown; no input sent";
                request.Done.Set();
                return;
            }
            try
            {
                switch (verb)
                {
                    case "ping":
                        Then(() =>
                        {
                            request.Reply = $"ok {Screen.width} {Screen.height} focused={QaFocusState.IsFocused(Application.isFocused)} frame={Time.frameCount}"
                                            + $" mouse={(Mouse.current != null && _mouse != null && Mouse.current.deviceId == _mouse.deviceId)}";
                            request.Done.Set();
                        });
                        return;
                    case "endturn":
                        Then(() =>
                        {
                            try
                            {
                                // Re-check at execution, not only when the request was queued.
                                if (!Active || !JondoFixMod.UseLocalRedirect || QaFocusState.IsFocused(Application.isFocused))
                                    throw new InvalidOperationException("End Turn requires the opted-in background local QA client");
                                string root = Environment.GetEnvironmentVariable("JONDO_EMULATOR_ROOT");
                                long.TryParse(Environment.GetEnvironmentVariable(QaTurnIntent.AccountEnvironment), out long account);
                                string dir = QaTurnIntent.DirectoryForRoot(root, account);
                                var ticket = QaTurnIntent.Read<QaTurnIntent.Ticket>(QaTurnIntent.TicketPath(dir));
                                if (ticket == null && account > 0)
                                {
                                    // Read the original slot for compatibility with the primary QA profile.
                                    dir = QaTurnIntent.DirectoryForRoot(root);
                                    ticket = QaTurnIntent.Read<QaTurnIntent.Ticket>(QaTurnIntent.TicketPath(dir));
                                }
                                if (ticket == null || (account > 0 && ticket.Account != 0 && ticket.Account != account))
                                    throw new InvalidOperationException("No announced local QA turn for this account");
                                string result = Interface.EndTurn(round =>
                                {
                                    if (round != ticket.Round || QaFocusState.IsFocused(Application.isFocused))
                                        throw new InvalidOperationException("The visible turn or focus has changed");
                                    QaTurnIntent.Write(QaTurnIntent.IntentPath(dir),
                                        new QaTurnIntent.Intent(ticket, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
                                });
                                request.Reply = "ok requested " + result;
                            }
                            catch (Exception ex) { request.Reply = "error: " + ex.Message; }
                            request.Done.Set();
                        });
                        return;
                    case "uiclick":
                    case "uisubmit":
                        Then(() =>
                        {
                            try { request.Reply = "ok " + Interface.Press(Int(1), Int(2), verb == "uisubmit"); }
                            catch (Exception ex) { request.Reply = "error: " + ex.Message; }
                            request.Done.Set();
                        });
                        return;
                    case "inputstate":
                        Then(() =>
                        {
                            var position = _mouse.position.ReadValue();
                            request.Reply = $"ok x={position.x} y={position.y} left={_mouse.leftButton.isPressed} device={_mouse.deviceId} lastUpdate={_mouse.lastUpdateTime} currentTime={InputState.currentTime} current={Mouse.current?.deviceId}";
                            request.Done.Set();
                        });
                        return;
                    case "ui":
                    case "find":
                    case "pick":
                    {
                        string rest = request.Line.TrimStart().Length > verb.Length ? request.Line.TrimStart().Substring(verb.Length).Trim() : "";
                        // «find -a query»: the hidden elements too.
                        bool all = verb == "find" && rest.StartsWith("-a ", StringComparison.Ordinal);
                        if (all) rest = rest.Substring(3).Trim();
                        Then(() =>
                        {
                            try
                            {
                                request.Reply = "ok " + (verb == "ui" ? Interface.Texts(rest)
                                                       : verb == "find" ? Interface.Find(rest, all)
                                                       : Interface.Pick(Int(1), Int(2)));
                            }
                            catch (Exception ex) { request.Reply = "error: " + ex.Message; }
                            request.Done.Set();
                        });
                        return;
                    }
                    case "settext":
                    case "settext!":
                    {
                        // «settext name text...»: the text may hold spaces, the name may not.
                        // «settext!» validates the field afterwards, as Enter would.
                        string rest = request.Line.TrimStart().Substring(verb.Length).TrimStart();
                        int space = rest.IndexOf(' ');
                        string name = space < 0 ? rest : rest.Substring(0, space);
                        string text = space < 0 ? "" : rest.Substring(space + 1);
                        bool submit = verb == "settext!";
                        Then(() =>
                        {
                            try { request.Reply = "ok " + Interface.SetText(name, text, submit); }
                            catch (Exception ex) { request.Reply = "error: " + ex.Message; }
                            request.Done.Set();
                        }, 2);
                        return;
                    }
                    case "shot":
                    {
                        // After whatever was asked before it has been played, at the end of a frame:
                        // a picture of the window as JPEG, no wider than asked (1600 by default) --
                        // or of a part of it («shot widest x y w h»), brought to that width, larger too.
                        int widest = Int(1, 1600);
                        var region = words.Length >= 6 ? new RectInt(Int(2), Int(3), Int(4), Int(5)) : (RectInt?)null;
                        string path = Path.Combine(Path.GetTempPath(), $"jondo-shot-{_port}.jpg");
                        Then(() => MelonCoroutines.Start(Shot(request, path, widest, region)));
                        return;
                    }
                    case "move":
                        Then(() => Pointer(Int(1), Int(2), _buttons), 2);
                        break;
                    case "click":
                    {
                        int x = Int(1), y = Int(2), times = Math.Max(1, Int(right ? 4 : 3, 1));
                        ushort bit = (ushort)(right ? 2 : 1);
                        Then(() => Pointer(x, y, _buttons), 3);
                        for (int i = 0; i < times; i++)
                        {
                            Then(() => Pointer(x, y, (ushort)(_buttons | bit), press: true), 3);
                            Then(() => Pointer(x, y, (ushort)(_buttons & ~bit)), 3);
                        }
                        break;
                    }
                    case "down":
                    case "up":
                    {
                        int x = Int(1), y = Int(2);
                        ushort bit = (ushort)(right ? 2 : 1);
                        Then(() => Pointer(x, y, verb == "down" ? (ushort)(_buttons | bit) : (ushort)(_buttons & ~bit), press: verb == "down"), 3);
                        break;
                    }
                    case "drag":
                    {
                        int x1 = Int(1), y1 = Int(2), x2 = Int(3), y2 = Int(4);
                        Then(() => Pointer(x1, y1, _buttons), 3);
                        Then(() => Pointer(x1, y1, (ushort)(_buttons | 1), press: true), 3);
                        for (int i = 1; i <= 10; i++)
                        {
                            int k = i;
                            Then(() => Pointer(x1 + (x2 - x1) * k / 10, y1 + (y2 - y1) * k / 10, _buttons), 1);
                        }
                        Then(() => Pointer(x2, y2, (ushort)(_buttons & ~1)), 3);
                        break;
                    }
                    case "scroll":
                    {
                        int x = Int(1), y = Int(2), notches = Int(3);
                        Then(() => Pointer(x, y, _buttons), 2);
                        Then(() => Pointer(x, y, _buttons, scroll: notches * 120f), 2);
                        break;
                    }
                    case "key":
                    {
                        var keys = new List<int>();
                        foreach (string name in (words.Length > 1 ? words[1] : "").Split('+', StringSplitOptions.RemoveEmptyEntries))
                        {
                            int key = KeyOf(name);
                            if (key <= 0) { request.Reply = $"error: unknown key {name}"; request.Done.Set(); return; }
                            keys.Add(key);
                        }
                        Then(() => { foreach (int k in keys) _keysDown.Add(k); Keys(); }, 3);
                        Then(() => { foreach (int k in keys) _keysDown.Remove(k); Keys(); }, 3);
                        break;
                    }
                    case "type":
                    {
                        string text = request.Line.TrimStart().Length > 5 ? request.Line.TrimStart().Substring(5) : "";
                        foreach (char c in text)
                        {
                            char ch = c;
                            Then(() => InputSystem.QueueTextEvent(_keyboard, ch, -1.0), 1);
                        }
                        Then(() => { }, 2);
                        break;
                    }
                    default:
                        request.Reply = $"error: unknown command {verb}";
                        request.Done.Set();
                        return;
                }
                Reply(request, "ok");
            }
            catch (Exception ex)
            {
                request.Reply = "error: " + ex.Message;
                request.Done.Set();
            }
        }

        /// <summary>
        /// The window as the person sees it, written to <paramref name="path"/>: read once the frame
        /// has been drawn, scaled down to <paramref name="widest"/> pixels across, and answered with
        /// the picture's size and the window's, to turn a point on it into one to click. With a
        /// <paramref name="region"/> (window pixels, top left), only that part, brought to
        /// <paramref name="widest"/> across even when larger -- a zoom --, and its corner answered too.
        /// </summary>
        private static IEnumerator Shot(Request request, string path, int widest, RectInt? region = null)
        {
            yield return new WaitForEndOfFrame();
            Texture2D full = null, small = null, part = null;
            RenderTexture scaled = null;
            try
            {
                full = ScreenCapture.CaptureScreenshotAsTexture();
                var picture = full;
                int rx = 0, ry = 0;
                if (region is RectInt wanted)
                {
                    rx = Math.Clamp(wanted.x, 0, full.width - 1);
                    ry = Math.Clamp(wanted.y, 0, full.height - 1);
                    int w = Math.Clamp(wanted.width, 1, full.width - rx), h = Math.Clamp(wanted.height, 1, full.height - ry);
                    // The texture's rows run from the bottom.
                    part = new Texture2D(w, h, TextureFormat.RGB24, false);
                    part.SetPixels(full.GetPixels(rx, full.height - ry - h, w, h));
                    part.Apply();
                    picture = part;
                }
                bool zoom = region != null && widest > 0 && picture.width != widest;
                if (zoom || widest > 0 && picture.width > widest)
                {
                    int width = widest, height = Math.Max(1, picture.height * widest / picture.width);
                    scaled = RenderTexture.GetTemporary(width, height);
                    Graphics.Blit(picture, scaled);
                    var previous = RenderTexture.active;
                    RenderTexture.active = scaled;
                    small = new Texture2D(width, height, TextureFormat.RGB24, false);
                    small.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    small.Apply();
                    RenderTexture.active = previous;
                    picture = small;
                }
                byte[] jpeg = ImageConversion.EncodeToJPG(picture, 85);
                File.WriteAllBytes(path, jpeg);
                int sourceWidth = region != null ? part.width : Screen.width, sourceHeight = region != null ? part.height : Screen.height;
                request.Reply = $"ok {path} {picture.width} {picture.height} {sourceWidth} {sourceHeight}"
                                + (region != null ? $" {rx} {ry}" : "");
            }
            catch (Exception ex)
            {
                request.Reply = "error: " + ex.Message;
            }
            finally
            {
                if (scaled != null) RenderTexture.ReleaseTemporary(scaled);
                if (full != null) UnityEngine.Object.Destroy(full);
                if (small != null) UnityEngine.Object.Destroy(small);
                if (part != null) UnityEngine.Object.Destroy(part);
                request.Done.Set();
            }
        }

        /// <summary>A MouseState sent as a state event: position (bottom-left origin), delta, scroll, buttons, clicks.</summary>
        private static void Pointer(int x, int y, ushort buttons, bool press = false, float scroll = 0f)
        {
            if (_mouse == null) return;
            var position = new Vector2(x, Screen.height - y);
            if (press)
            {
                _clickCount = (ushort)(Time.unscaledTime - _lastPress < 0.4f ? _clickCount + 1 : 1);
                _lastPress = Time.unscaledTime;
            }
            _mouse.MakeCurrent();
            InputSystem.QueueStateEvent(_mouse, new MouseState
            {
                position = position,
                delta = position - _position,
                scroll = new Vector2(0f, scroll),
                buttons = buttons,
                displayIndex = 0,
                clickCount = _clickCount
            }, -1);
            _position = position;
            _buttons = buttons;
        }

        /// <summary>The keyboard's whole state: one bit per key held.</summary>
        private static void Keys()
        {
            if (_keyboard == null) return;
            _keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(_keysDown, k => (Key)k))), -1);
        }


        /// <summary>"enter", "esc", "ctrl", "a", "1", "f5" or any name of Unity's Key.</summary>
        private static int KeyOf(string name)
        {
            string n = name.Trim().ToLowerInvariant();
            switch (n)
            {
                case "return": n = "enter"; break;
                case "esc": n = "escape"; break;
                case "ctrl": case "control": n = "leftctrl"; break;
                case "shift": n = "leftshift"; break;
                case "alt": n = "leftalt"; break;
                case "up": n = "uparrow"; break;
                case "down": n = "downarrow"; break;
                case "left": n = "leftarrow"; break;
                case "right": n = "rightarrow"; break;
                case "del": n = "delete"; break;
            }
            if (n.Length == 1 && n[0] >= '0' && n[0] <= '9') n = "digit" + n;
            return Enum.TryParse(n, true, out Key key) ? (int)key : 0;
        }
    }
}
