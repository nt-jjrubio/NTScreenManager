using System.Text.Json.Nodes;
using NTScreenManager.Core.Profiles;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public sealed class ProfileStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"ntscreenmanager-tests-{Guid.NewGuid():N}");
    private readonly List<string> _backups = [];
    private readonly string _path;
    private readonly ProfileStore _store;

    public ProfileStoreTests()
    {
        // La subcarpeta no existe: el almacén debe crearla.
        _path = Path.Combine(_directory, "datos", "profiles.json");
        _store = new ProfileStore(_path, _backups.Add);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private static void AssertSame(IReadOnlyList<DisplayProfile> expected, IReadOnlyList<DisplayProfile> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        Assert.All(expected.Zip(actual), pair =>
        {
            // La lista de monitores se compara aparte: en un record se compararía por referencia.
            Assert.Equal(pair.First.Monitors, pair.Second.Monitors.AsEnumerable());
            Assert.Equal(pair.First, pair.Second with { Monitors = pair.First.Monitors });
        });
    }

    [Theory]
    [MemberData(nameof(AllFixtures.Names), MemberType = typeof(AllFixtures))]
    public void Guardar_y_cargar_da_exactamente_los_mismos_datos(string fixture)
    {
        var saved = _store.Update(p => p.Add("Diseño «ñ» 1+1", ProfileCapture.FromSnapshot(AllFixtures.Load(fixture))));

        AssertSame(saved.Items, _store.Load().Items);
        Assert.Empty(_backups);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(20)]
    public void Conserva_cualquier_numero_de_perfiles_y_su_orden(int count)
    {
        var monitors = ProfileCapture.FromSnapshot(SyntheticSnapshot.Create(2, 2));
        var saved = _store.Update(profiles =>
        {
            for (var i = count; i > 0; i--)
            {
                profiles.Add($"Perfil {i}", monitors);
            }
        });

        Assert.Equal(count, saved.Items.Count);
        AssertSame(saved.Items, _store.Load().Items);
    }

    [Fact]
    public void Sin_archivo_no_hay_perfiles_ni_se_crea_nada()
    {
        Assert.Empty(_store.Load().Items);
        Assert.False(Directory.Exists(_directory));
    }

    [Fact]
    public void Escribe_el_formato_documentado()
    {
        _store.Update(p => p.Add("Trabajo", ProfileCapture.FromSnapshot(Fixture.Load("real-3-activos"))));

        var file = JsonNode.Parse(File.ReadAllText(_path))!;
        var monitor = file["profiles"]![0]!["monitors"]![0]!;

        Assert.Equal(1, (int)file["version"]!);
        Assert.False((bool)file["profiles"]![0]!["confirmed"]!);
        Assert.Equal(
            ["devicePath", "friendlyName", "position", "resolution", "refresh", "rotation", "pixelFormat", "scaling", "targetMode"],
            monitor.AsObject().Select(property => property.Key));
        Assert.Equal("none", (string)monitor["rotation"]!);
        Assert.Equal("32bpp", (string)monitor["pixelFormat"]!);
        Assert.Equal("identity", (string)monitor["scaling"]!);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ \"version\": 1, \"profiles\": [ {")]
    [InlineData("{ \"profiles\": [] }")]
    [InlineData("{ \"version\": 0, \"profiles\": [] }")]
    [InlineData("{ \"version\": 1 }")]
    [InlineData("{ \"version\": 1, \"profiles\": [ null ] }")]
    [InlineData("{ \"version\": 1, \"profiles\": [ { \"id\": \"7c9e6679-7425-40de-944b-e07fc1f90ae7\", \"name\": \"A\", \"monitors\": [] } ] }")]
    [InlineData("{ \"version\": 1, \"profiles\": [ { \"id\": \"7c9e6679-7425-40de-944b-e07fc1f90ae7\", \"name\": \"A\", \"monitors\": [ { \"devicePath\": \"x\" } ] } ] }")]
    public void Un_archivo_danado_se_conserva_como_bak_y_se_avisa(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, content);

        Assert.Empty(_store.Load().Items);

        Assert.Equal([$"{_path}.bak"], _backups);
        Assert.Equal(content, File.ReadAllText(_backups[0]));
    }

    [Fact]
    public void Un_segundo_archivo_danado_no_pisa_la_copia_anterior()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, "primero");
        _store.Load();
        File.WriteAllText(_path, "segundo");
        _store.Load();

        Assert.Equal(["primero", "segundo"], _backups.Select(File.ReadAllText));
    }

    [Fact]
    public void Un_formato_mas_reciente_no_se_toca()
    {
        const string content = "{ \"version\": 2, \"loQueSea\": true }";
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, content);

        Assert.Throws<ProfileException>(() => _store.Load());
        Assert.Throws<ProfileException>(() => _store.Update(_ => { }));

        Assert.Equal(content, File.ReadAllText(_path));
        Assert.Empty(_backups);
    }

    [Fact]
    public void Si_el_cambio_falla_el_archivo_queda_igual_y_sin_temporales()
    {
        var monitors = ProfileCapture.FromSnapshot(SyntheticSnapshot.Create(1, 1));
        _store.Update(p => p.Add("A", monitors));
        var before = File.ReadAllText(_path);

        Assert.Throws<ProfileException>(() => _store.Update(p => { p.Add("B", monitors); p.Add("a", monitors); }));

        Assert.Equal(before, File.ReadAllText(_path));
        Assert.Equal([_path], Directory.GetFiles(Path.GetDirectoryName(_path)!));
    }

    [Fact]
    public void Dos_instancias_a_la_vez_no_pierden_cambios()
    {
        var monitors = ProfileCapture.FromSnapshot(SyntheticSnapshot.Create(1, 1));

        Parallel.For(0, 20, i => new ProfileStore(_path, _backups.Add).Update(p => p.Add($"Perfil {i}", monitors)));

        Assert.Equal(20, _store.Load().Items.Count);
    }
}
