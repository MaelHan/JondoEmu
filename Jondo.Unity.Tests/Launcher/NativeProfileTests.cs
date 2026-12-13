using Jondo.Unity.Launcher;
using Jondo.Unity.Launcher.Security;
using Xunit;

namespace Jondo.Unity.Tests.Launcher;

[CollectionDefinition("Desktop profile environment", DisableParallelization = true)]
public sealed class DesktopProfileEnvironment { }

[Collection("Desktop profile environment")]
public sealed class NativeProfileTests
{
    [Fact]
    public void An_explicit_profile_keeps_preferences_and_data_in_separate_absolute_directories()
    {
        string profile = Path.Combine(Path.GetTempPath(), "jondo-profile-" + Guid.NewGuid().ToString("N"));
        string? previous = Environment.GetEnvironmentVariable("MMOPP_JONDO_PROFILE");
        try
        {
            Environment.SetEnvironmentVariable("MMOPP_JONDO_PROFILE", profile);
            Assert.False(Directory.Exists(profile));
            Assert.Equal(Path.Combine(profile, "Roaming"), UserDirectories.Configuration);
            Assert.Equal(Path.Combine(profile, "Local"), UserDirectories.Data);
            Assert.Equal(Path.Combine(profile, "Roaming", "Jondo", "lanzador.cfg"), ClientInstallation.PreferencesFile);
            Assert.False(Directory.Exists(profile));
        }
        finally
        {
            Environment.SetEnvironmentVariable("MMOPP_JONDO_PROFILE", previous);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Without_an_explicit_profile_the_native_directories_are_preserved(string? profile)
    {
        string? previous = Environment.GetEnvironmentVariable("MMOPP_JONDO_PROFILE");
        try
        {
            Environment.SetEnvironmentVariable("MMOPP_JONDO_PROFILE", profile);
            Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData,
                Environment.SpecialFolderOption.DoNotVerify), UserDirectories.Configuration);
            Assert.Equal(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify), UserDirectories.Data);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MMOPP_JONDO_PROFILE", previous);
        }
    }

    [Theory]
    [InlineData("profiles/pts")]
    [InlineData(".")]
    [InlineData("D:PTS")]
    [InlineData("\\PTS")]
    [InlineData(" ")]
    public void A_relative_profile_is_rejected_instead_of_using_another_accounts_profile(string profile)
    {
        string? previous = Environment.GetEnvironmentVariable("MMOPP_JONDO_PROFILE");
        try
        {
            Environment.SetEnvironmentVariable("MMOPP_JONDO_PROFILE", profile);
            Assert.Throws<InvalidOperationException>(() => UserDirectories.Configuration);
            Assert.Throws<InvalidOperationException>(() => UserDirectories.Data);
        }
        finally
        {
            Environment.SetEnvironmentVariable("MMOPP_JONDO_PROFILE", previous);
        }
    }

    [Fact]
    public void A_first_linux_launch_uses_absolute_xdg_paths_and_publishes_a_private_key()
    {
        if (!OperatingSystem.IsLinux()) return;
        string directory = Path.Combine(Path.GetTempPath(), "jondo-first-profile-" + Guid.NewGuid().ToString("N"));
        string? oldConfig = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
        string? oldData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        string? oldProfile = Environment.GetEnvironmentVariable("MMOPP_JONDO_PROFILE");
        try
        {
            Environment.SetEnvironmentVariable("MMOPP_JONDO_PROFILE", null);
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", directory);
            Environment.SetEnvironmentVariable("XDG_DATA_HOME", directory);
            Assert.False(Directory.Exists(directory));
            Assert.Equal(directory, UserDirectories.Configuration);
            Assert.Equal(directory, UserDirectories.Data);
            Assert.Equal(Path.Combine(directory, "Jondo", "lanzador.cfg"), ClientInstallation.PreferencesFile);
            string encrypted = SecretStore.Protect("first-launch-secret");
            Assert.StartsWith("aesgcm:", encrypted);
            Assert.Equal("first-launch-secret", SecretStore.Unprotect(encrypted));
            string key = Path.Combine(directory, "Jondo", "clave.bin");
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(key));
            Assert.Equal(32, new FileInfo(key).Length);
        }
        finally
        {
            Environment.SetEnvironmentVariable("XDG_CONFIG_HOME", oldConfig);
            Environment.SetEnvironmentVariable("XDG_DATA_HOME", oldData);
            Environment.SetEnvironmentVariable("MMOPP_JONDO_PROFILE", oldProfile);
            if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
        }
    }
}
