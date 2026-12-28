using NTScreenManager.Core.Integration;

namespace NTScreenManager.Tests;

public sealed class ErrorLogTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"ntsm-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Appends_entries_with_exception_type_and_message()
    {
        var log = new ErrorLog(_directory);

        log.Write("Primera línea");
        log.Write(new InvalidOperationException("Señal perdida"));

        var text = File.ReadAllText(log.CurrentPath);
        Assert.Contains("Primera línea", text);
        Assert.Contains("System.InvalidOperationException: Señal perdida", text);
    }

    [Fact]
    public void Never_exceeds_the_limit_and_keeps_the_latest_entry()
    {
        const int limit = 1000;
        var log = new ErrorLog(_directory, limit);

        for (var i = 0; i < 100; i++)
        {
            log.Write($"Entrada {i}");
            Assert.True(new FileInfo(log.CurrentPath).Length <= limit);
        }

        Assert.Equal(2, Directory.GetFiles(_directory).Length);
        Assert.True(new FileInfo(log.PreviousPath).Length <= limit);
        Assert.Contains("Entrada 99", File.ReadAllText(log.CurrentPath));
    }

    [Fact]
    public void Cuts_huge_messages()
    {
        var log = new ErrorLog(_directory);

        log.Write(new string('x', 5_000_000));

        Assert.True(new FileInfo(log.CurrentPath).Length < 20_000);
    }

    [Fact]
    public void Concurrent_writes_are_all_kept()
    {
        var log = new ErrorLog(_directory);

        Parallel.For(0, 200, i => log.Write($"Entrada {i}"));

        Assert.Equal(200, File.ReadAllLines(log.CurrentPath).Length);
    }

    [Fact]
    public void A_write_failure_is_ignored()
    {
        // Hay un archivo donde debería ir la carpeta.
        File.WriteAllText(_directory, "");
        try
        {
            new ErrorLog(_directory).Write("Nada");
        }
        finally
        {
            File.Delete(_directory);
        }
    }
}
