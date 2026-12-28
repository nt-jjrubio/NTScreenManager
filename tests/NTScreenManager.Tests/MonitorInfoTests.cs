using NTScreenManager.Core.Displays;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public class MonitorInfoTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(2, 2)]
    [InlineData(6, 2)]
    [InlineData(6, 6)]
    public void Devuelve_cada_monitor_conectado_una_sola_vez(int connected, int active)
    {
        var monitors = MonitorInfo.FromSnapshot(SyntheticSnapshot.Create(connected, active));

        Assert.Equal(connected, monitors.Count);
        Assert.Equal(connected, monitors.Select(m => m.DevicePath).Distinct().Count());
        Assert.Equal(active, monitors.Count(m => m.IsActive));
        Assert.Single(monitors, m => m.IsPrimary);
    }

    [Fact]
    public void Un_monitor_apagado_conserva_el_nombre_y_no_tiene_datos_de_imagen()
    {
        var monitor = MonitorInfo.FromSnapshot(SyntheticSnapshot.Create(2, 1))[1];

        Assert.Equal("Monitor 2", monitor.Name);
        Assert.False(monitor.IsActive);
        Assert.Null(monitor.Resolution);
        Assert.Null(monitor.Position);
    }

    [Theory]
    [InlineData(OutputTechnology.Internal, "Pantalla integrada")]
    [InlineData(OutputTechnology.Hdmi, "Monitor (HDMI)")]
    public void Sin_nombre_usa_uno_generico_con_el_conector(OutputTechnology connector, string expected)
    {
        var snapshot = SyntheticSnapshot.Create(1, 1);
        snapshot = snapshot with
        {
            Paths = snapshot.Paths.Select(p => p with { Target = p.Target with { OutputTechnology = connector } }).ToList(),
            TargetNames = [snapshot.TargetNames[0] with { FriendlyName = "" }],
        };

        Assert.Equal(expected, MonitorInfo.FromSnapshot(snapshot)[0].Name);
    }

    [Fact]
    public void Lee_el_volcado_real_con_tres_monitores_activos()
    {
        var monitors = MonitorInfo.FromSnapshot(Fixture.Load("real-3-activos"));

        Assert.Equal(3, monitors.Count);
        Assert.All(monitors, m => Assert.True(m.IsActive));
        Assert.Equal(new PixelSize(1920, 1200), Assert.Single(monitors, m => m.IsPrimary).Resolution);
        Assert.Contains(monitors, m => m.Position == new PixelPoint(-2868, -1440));
    }

    [Theory]
    [InlineData("real-1-de-3-activo", 1)]
    [InlineData("real-2-de-3-activos", 2)]
    [InlineData("real-girado-90", 1)]
    public void Los_volcados_reales_incluyen_los_monitores_apagados(string fixture, int active)
    {
        var monitors = MonitorInfo.FromSnapshot(Fixture.Load(fixture));

        Assert.Equal(3, monitors.Count);
        Assert.Equal(active, monitors.Count(m => m.IsActive));
        Assert.Single(monitors, m => m.IsPrimary);
    }

    [Fact]
    public void Un_monitor_girado_intercambia_ancho_y_alto_en_el_escritorio()
    {
        var monitor = Assert.Single(MonitorInfo.FromSnapshot(Fixture.Load("real-girado-90")), m => m.IsActive);

        Assert.Equal(DisplayRotation.Rotate90, monitor.Rotation);
        Assert.Equal(new PixelSize(2560, 1440), monitor.Resolution);
        Assert.Equal(new PixelSize(1440, 2560), monitor.DesktopSize);
    }
}
