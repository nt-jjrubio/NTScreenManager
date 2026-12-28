using Microsoft.Win32;
using NTScreenManager.Core.Integration;

namespace NTScreenManager.Tests;

/// <summary>Usa una clave propia del registro, nunca la de inicio de Windows.</summary>
public sealed class AutoStartTests : IDisposable
{
    private const string Exe = @"C:\Carpeta con espacios\ntscreenmanager.exe";
    private const string TestRoot = @"Software\NTScreenManager.Tests";

    private readonly string _baseKey = $@"{TestRoot}\{Guid.NewGuid():N}";
    private readonly AutoStart _autoStart;

    public AutoStartTests() => _autoStart = new AutoStart(Exe, _baseKey);

    private string RunKey => $@"HKEY_CURRENT_USER\{_baseKey}\Run";

    private string ApprovedKey => $@"HKEY_CURRENT_USER\{_baseKey}\Explorer\StartupApproved\Run";

    private object? Entry => Registry.GetValue(RunKey, "NTScreenManager", null);

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_baseKey, throwOnMissingSubKey: false);
        using var root = Registry.CurrentUser.OpenSubKey(TestRoot);
        if (root is { SubKeyCount: 0 })
        {
            Registry.CurrentUser.DeleteSubKey(TestRoot, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void Is_disabled_by_default() => Assert.False(_autoStart.IsEnabled());

    [Fact]
    public void Enabling_writes_the_quoted_path()
    {
        _autoStart.SetEnabled(true);

        Assert.True(_autoStart.IsEnabled());
        Assert.Equal($"\"{Exe}\"", Entry);
    }

    [Fact]
    public void Disabling_removes_only_our_entry()
    {
        Registry.SetValue(RunKey, "Otra", "otra.exe");
        _autoStart.SetEnabled(true);

        _autoStart.SetEnabled(false);
        _autoStart.SetEnabled(false);

        Assert.False(_autoStart.IsEnabled());
        Assert.Null(Entry);
        Assert.Equal("otra.exe", Registry.GetValue(RunKey, "Otra", null));
    }

    [Fact]
    public void An_entry_for_another_copy_does_not_count_and_is_replaced()
    {
        Registry.SetValue(RunKey, "NTScreenManager", @"""C:\Otra\ntscreenmanager.exe""");
        Assert.False(_autoStart.IsEnabled());

        _autoStart.SetEnabled(true);

        Assert.Equal($"\"{Exe}\"", Entry);
    }

    [Theory]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void Respects_the_task_manager_switch(byte state, bool expected)
    {
        _autoStart.SetEnabled(true);
        Registry.SetValue(ApprovedKey, "NTScreenManager", new byte[] { state, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });
        Assert.Equal(expected, _autoStart.IsEnabled());

        _autoStart.SetEnabled(true);

        Assert.True(_autoStart.IsEnabled());
    }
}
