using System;
using System.IO;
using JondoFix;
using Jondo.Unity.Server.Network;
using Xunit;

namespace Jondo.Unity.Tests.Combat;

public sealed class NativeQaTurnIntentTests
{
    private static readonly QaTurnIntent.Ticket Turn = new("unique-ticket", 123, 4, 0, 55);
    private const long Now = 1700000000000L;

    [Theory]
    [InlineData(false, false, false, false, true)]
    [InlineData(false, true, true, false, true)]
    [InlineData(true, false, false, false, true)]  // normal players keep normal AFK behavior
    [InlineData(true, true, false, true, false)]   // the harness still cannot pass another player
    [InlineData(true, false, true, false, false)]  // unsolicited QA AFK remains ignored
    [InlineData(true, false, true, true, true)]
    [InlineData(true, true, true, true, true)]
    public void A_pass_is_only_reclassified_for_an_explicit_eligible_qa_turn(
        bool afk, bool harness, bool eligible, bool intent, bool expected)
        => Assert.Equal(expected, NativeQaCombatClock.ShouldAccept(afk, harness, eligible, intent));

    [Fact]
    public void Portable_profiles_use_the_same_explicit_emulator_root()
    {
        string root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "qa-root"));
        Assert.Equal(Path.Combine(root, "Runtime", "native-qa-turn"), QaTurnIntent.DirectoryForRoot(root));
        Assert.Throws<InvalidOperationException>(() => QaTurnIntent.DirectoryForRoot("relative-root"));
        Assert.Throws<InvalidOperationException>(() => QaTurnIntent.DirectoryForRoot(""));
    }

    [Fact]
    public void Intent_must_match_exact_ticket_and_be_fresh()
    {
        Assert.True(QaTurnIntent.Matches(Turn, new(Turn, Now), Now));
        Assert.True(QaTurnIntent.Matches(Turn, new(Turn, Now - QaTurnIntent.MaxIntentAgeMs), Now));
        Assert.False(QaTurnIntent.Matches(Turn, new(Turn, Now + 1), Now));
        Assert.False(QaTurnIntent.Matches(Turn, new(Turn, long.MinValue), Now));
        Assert.False(QaTurnIntent.Matches(Turn, new(Turn, Now - QaTurnIntent.MaxIntentAgeMs - 1), Now));
        foreach (var other in new[] { Turn with { Nonce = "old" }, Turn with { Fight = 124 },
            Turn with { Round = 5 }, Turn with { Slot = 1 }, Turn with { Character = 56 } })
            Assert.False(QaTurnIntent.Matches(Turn, new(other, Now), Now));
    }

    [Fact]
    public void Parallel_solo_acknowledgements_are_consumed_from_separate_account_directories()
    {
        string root = Path.Combine(Path.GetTempPath(), "jondo-qa-test-" + Guid.NewGuid().ToString("N"));
        string first = QaTurnIntent.DirectoryForRoot(root, 44);
        string second = QaTurnIntent.DirectoryForRoot(root, 45);
        var firstTurn = Turn with { Account = 44 };
        var secondTurn = Turn with { Account = 45, Fight = 124, Nonce = "separate-ticket" };

        try
        {
            QaTurnIntent.Write(QaTurnIntent.IntentPath(first), new QaTurnIntent.Intent(firstTurn, Now));
            QaTurnIntent.Write(QaTurnIntent.IntentPath(second), new QaTurnIntent.Intent(secondTurn, Now));
            Assert.True(QaTurnIntent.Consume(first, firstTurn, Now));
            Assert.True(QaTurnIntent.Consume(second, secondTurn, Now));

            var oldClient = new QaTurnIntent.Intent(firstTurn with { Account = 0 }, Now);
            QaTurnIntent.Write(QaTurnIntent.IntentPath(first), oldClient);
            Assert.False(QaTurnIntent.Consume(first, firstTurn, Now));

            string legacy = QaTurnIntent.DirectoryForRoot(root);
            QaTurnIntent.Write(QaTurnIntent.IntentPath(legacy), oldClient);
            Assert.True(QaTurnIntent.Consume(legacy, firstTurn, Now, allowLegacyAccount: true));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact]
    public void Acknowledgement_is_consumed_once_and_bad_files_fail_closed()
    {
        string dir = Path.Combine(Path.GetTempPath(), "jondo-qa-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            string path = QaTurnIntent.IntentPath(dir);
            QaTurnIntent.Write(path, new QaTurnIntent.Intent(Turn, Now));
            Assert.True(QaTurnIntent.Consume(dir, Turn, Now));
            Assert.False(QaTurnIntent.Consume(dir, Turn, Now));
            QaTurnIntent.Write(path, new QaTurnIntent.Intent(Turn with { Round = 5 }, Now));
            Assert.False(QaTurnIntent.Consume(dir, Turn, Now));
            Assert.False(File.Exists(path));
            File.WriteAllText(path, "not json");
            Assert.False(QaTurnIntent.Consume(dir, Turn, Now));
            Assert.False(File.Exists(path));
        }
        finally { Directory.Delete(dir, true); }
    }
}
