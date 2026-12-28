using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public class ConfigurationBuilderTests
{
    private static readonly DisplaySnapshot Six = SyntheticSnapshot.Create(6, 6);
    private static readonly IReadOnlyList<ProfileMonitor> SixMonitors = ProfileCapture.FromSnapshot(Six);

    /// <summary>Aplica el perfil en una API falsa y devuelve lo que se lee después.</summary>
    private static IReadOnlyList<ProfileMonitor> ApplyTo(DisplaySnapshot snapshot, IReadOnlyList<ProfileMonitor> monitors)
    {
        var configuration = ConfigurationBuilder.Build(monitors, snapshot);
        AssertDistinctSources(configuration);

        var api = new FakeDisplayApi(snapshot);
        api.Apply(configuration, allowChanges: false);
        return ProfileCapture.FromSnapshot(api.Query());
    }

    private static void AssertDistinctSources(DisplayConfiguration configuration) =>
        Assert.Equal(
            configuration.Paths.Count,
            configuration.Paths.Select(p => (p.Source.AdapterId, p.Source.Id)).Distinct().Count());

    private static void AssertSame(IEnumerable<ProfileMonitor> expected, IEnumerable<ProfileMonitor> actual) =>
        Assert.Equal(expected.OrderBy(m => m.DevicePath), actual.OrderBy(m => m.DevicePath));

    [Theory]
    [MemberData(nameof(AllFixtures.Names), MemberType = typeof(AllFixtures))]
    public void Capturar_y_aplicar_reproduce_la_misma_configuracion(string fixture)
    {
        var snapshot = AllFixtures.Load(fixture);
        var profile = ProfileCapture.FromSnapshot(snapshot);

        AssertSame(profile, ApplyTo(snapshot, profile));
    }

    [Theory]
    [InlineData("real-1-de-3-activo")]
    [InlineData("real-2-de-3-activos")]
    [InlineData("real-3-activos")]
    [InlineData("real-girado-90")]
    public void Se_llega_a_cada_perfil_real_desde_cualquier_otro(string destination)
    {
        var profile = ProfileCapture.FromSnapshot(Fixture.Load(destination));

        foreach (var origin in new[] { "real-1-de-3-activo", "real-2-de-3-activos", "real-3-activos", "real-girado-90" })
        {
            AssertSame(profile, ApplyTo(Fixture.Load(origin), profile));
        }
    }

    [Theory]
    [InlineData(new[] { 0, 1 }, new[] { 0, 1 })] // iguales
    [InlineData(new[] { 0, 1, 2 }, new[] { 2, 3 })] // solapados
    [InlineData(new[] { 0, 1, 2 }, new[] { 3, 4, 5 })] // sin ninguno en común
    public void Cambia_entre_conjuntos_de_monitores(int[] from, int[] to)
    {
        var api = new FakeDisplayApi(Six);
        api.Apply(ConfigurationBuilder.Build(from.Select(i => SixMonitors[i]).ToList(), Six), false);
        var profile = to.Select(i => SixMonitors[i]).ToList();

        AssertSame(profile, ApplyTo(api.Current, profile));
    }

    [Fact]
    public void Funciona_con_los_identificadores_cambiados_tras_reiniciar()
    {
        var before = Fixture.Load("real-2-de-3-activos");
        var profile = ProfileCapture.FromSnapshot(before);

        AssertSame(profile, ApplyTo(SyntheticSnapshot.AfterReboot(before), profile));
    }

    [Fact]
    public void Un_monitor_ausente_se_indica_por_su_nombre()
    {
        var exception = Assert.Throws<ProfileException>(
            () => ConfigurationBuilder.Build(SixMonitors, SyntheticSnapshot.Create(4, 1)));

        Assert.Contains("Monitor 5, Monitor 6", exception.Message);
        Assert.DoesNotContain("Monitor 4", exception.Message);
    }

    [Fact]
    public void Rechaza_un_perfil_vacio_o_con_un_monitor_repetido()
    {
        Assert.Throws<ProfileException>(() => ConfigurationBuilder.Build([], Six));
        Assert.Throws<ProfileException>(() => ConfigurationBuilder.Build([SixMonitors[0], SixMonitors[0]], Six));
    }

    [Fact]
    public void Distingue_dos_monitores_del_mismo_modelo()
    {
        var snapshot = SyntheticSnapshot.Create(2, 2);
        snapshot = snapshot with { TargetNames = snapshot.TargetNames.Select(n => n with { FriendlyName = "Igual" }).ToList() };
        var second = ProfileCapture.FromSnapshot(snapshot)[1] with { Position = new PixelPoint(0, 0) };

        var result = Assert.Single(ApplyTo(snapshot, [second]));

        Assert.Equal(second, result);
    }

    [Fact]
    public void Con_dos_adaptadores_cada_monitor_usa_el_suyo()
    {
        var snapshot = SyntheticSnapshot.Combine(
            SyntheticSnapshot.Create(2, 2),
            SyntheticSnapshot.Create(2, 2, adapter: 0x2000, first: 3));
        var profile = ProfileCapture.FromSnapshot(snapshot);

        var configuration = ConfigurationBuilder.Build(profile, snapshot);

        Assert.All(configuration.Paths, p => Assert.Equal(p.Source.AdapterId, p.Target.AdapterId));
        Assert.Equal(2, configuration.Paths.Select(p => p.Source.AdapterId).Distinct().Count());
        AssertSame(profile, ApplyTo(snapshot, profile));
    }

    [Fact]
    public void Conserva_coordenadas_negativas_y_rotacion()
    {
        ProfileMonitor[] profile =
        [
            SixMonitors[0],
            SixMonitors[1] with { Position = new PixelPoint(-1080, -300), Rotation = DisplayRotation.Rotate270 },
        ];

        AssertSame(profile, ApplyTo(Six, profile));
    }

    [Fact]
    public void Recoloca_los_sources_si_un_monitor_solo_admite_uno_ya_ocupado()
    {
        // El monitor 1 ocupa el source 0, que es el único que admite el monitor 2.
        var snapshot = SyntheticSnapshot.Create(2, 1);
        snapshot = snapshot with { Paths = snapshot.Paths.Where(p => p.Target.Id != 101 || p.Source.Id == 0).ToList() };
        var profile = ProfileCapture.FromSnapshot(SyntheticSnapshot.Create(2, 2));

        AssertSame(profile, ApplyTo(snapshot, profile));
    }

    [Fact]
    public void Avisa_si_no_hay_sources_para_todos()
    {
        var snapshot = Six with { Paths = Six.Paths.Where(p => p.Source.Id < 3).ToList() };

        Assert.Throws<ProfileException>(() => ConfigurationBuilder.Build(SixMonitors, snapshot));
    }
}
