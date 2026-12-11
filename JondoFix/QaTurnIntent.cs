using System;
using System.IO;
using System.Globalization;
using System.Text.Json;

namespace JondoFix
{
    // Shared by the local emulator and its opt-in native QA client. No game packet is forged.
    // The server creates a ticket for a single announced player turn; a deliberate client action
    // can acknowledge it once. Ordinary clients never create or consume these files.
    internal static class QaTurnIntent
    {
        internal const long MaxIntentAgeMs = 2500;
        internal sealed record Ticket(string Nonce, long Fight, int Round, int Slot, long Character, long Account = 0);
        internal sealed record Intent(Ticket Turn, long At);
        // The portable launcher gives server and client different AppData profiles.
        // Both must use the explicitly configured emulator root, not either profile.
        internal static string DirectoryForRoot(string root, long account = 0)
        {
            if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root))
                throw new InvalidOperationException("No absolute local emulator root configured");
            string directory = Path.Combine(root, "Runtime", "native-qa-turn");
            return account > 0 ? Path.Combine(directory, account.ToString(CultureInfo.InvariantCulture)) : directory;
        }
        internal const string AccountEnvironment = "JONDO_TEST_TURN_ACCOUNT";

        internal static string TicketPath(string directory) => Path.Combine(directory, "ticket.json");
        internal static string IntentPath(string directory) => Path.Combine(directory, "intent.json");

        internal static bool Matches(Ticket expected, Intent actual, long now)
            => expected != null && actual != null && actual.Turn == expected
                && !string.IsNullOrEmpty(expected.Nonce)
                && actual.At <= now && actual.At >= now - MaxIntentAgeMs;

        internal static T Read<T>(string path) where T : class
        {
            try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path)); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (JsonException) { return null; }
        }

        internal static void Write<T>(string path, T value)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(tmp, JsonSerializer.Serialize(value));
                File.Move(tmp, path, true);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        internal static void Remove(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        // Caller serializes consumption per QA turn. An expired, malformed or mismatched
        // acknowledgement fails closed and is discarded; a second read cannot replay it.
        internal static bool Consume(string directory, Ticket expected, long now, bool allowLegacyAccount = false)
        {
            string path = IntentPath(directory);
            var intent = Read<Intent>(path);
            Remove(path);
            if (allowLegacyAccount && intent?.Turn is { Account: 0 } legacy)
                intent = intent with { Turn = legacy with { Account = expected.Account } };
            return Matches(expected, intent, now) && !File.Exists(path);
        }
    }
}
