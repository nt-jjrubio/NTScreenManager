using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public sealed class LayoutTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"ntscreenmanager-tests-{Guid.NewGuid():N}");
    private readonly List<string> _backups = [];
    private readonly string _path;
    private readonly LayoutStore _store;

    public LayoutTests()
    {
        _path = Path.Combine(_directory, "layouts.json");
        _store = new LayoutStore(_path, _backups.Add);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Guarda_una_disposicion_por_combinacion_de_monitores_y_la_actualiza()
    {
        var two = SyntheticSnapshot.Create(2, 2);
        var moved = two with
        {
            Modes = two.Modes.Select(m => m.Source is { Position.X: > 0 }
                ? m with { Source = m.Source with { Position = new PixelPoint(-1920, 50) } }
                : m).ToList(),
        };

        _store.RememberCurrent(new FakeDisplayApi(two));
        _store.RememberCurrent(new FakeDisplayApi(SyntheticSnapshot.Create(3, 3)));
        _store.RememberCurrent(new FakeDisplayApi(moved));

        var layouts = _store.Load();
        Assert.Equal(2, layouts.Items.Count);
        var expected = ProfileCapture.FromSnapshot(moved);
        Assert.Equal(expected, layouts.Find(expected.Select(m => m.DevicePath))!.AsEnumerable());
        Assert.Empty(_backups);
    }

    [Theory]
    [InlineData(2, 1, false)] // falta uno por activar
    [InlineData(1, 1, false)] // con un solo monitor no hay nada que extender
    [InlineData(2, 2, true)] // escritorio remoto
    public void No_guarda_si_no_es_una_disposicion_extendida(int connected, int active, bool remote)
    {
        _store.RememberCurrent(new FakeDisplayApi(SyntheticSnapshot.Create(connected, active)) { IsRemoteSession = remote });

        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void No_guarda_pantallas_duplicadas()
    {
        _store.RememberCurrent(new FakeDisplayApi(SyntheticSnapshot.Mirror(SyntheticSnapshot.Create(2, 2))));

        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void No_reescribe_el_archivo_si_nada_ha_cambiado()
    {
        var api = new FakeDisplayApi(Fixture.Load("real-3-activos"));
        _store.RememberCurrent(api);
        var date = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(_path, date);

        _store.RememberCurrent(api);

        Assert.Equal(date, File.GetLastWriteTimeUtc(_path));
    }

    [Theory]
    [InlineData("roto")]
    [InlineData("{ \"version\": 1, \"layouts\": [ { \"monitors\": [] } ] }")]
    public void Un_archivo_danado_se_conserva(string content)
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(_path, content);

        Assert.Empty(_store.Load().Items);
        Assert.Equal(content, File.ReadAllText(Assert.Single(_backups)));
    }
}
