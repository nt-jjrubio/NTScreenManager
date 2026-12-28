using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public class ProfileCaptureTests
{
    [Theory]
    [MemberData(nameof(AllFixtures.Names), MemberType = typeof(AllFixtures))]
    public void Captura_exactamente_los_monitores_activos(string fixture)
    {
        var snapshot = AllFixtures.Load(fixture);
        var active = MonitorInfo.FromSnapshot(snapshot).Where(m => m.IsActive).OrderBy(m => m.DevicePath);

        var captured = ProfileCapture.FromSnapshot(snapshot).OrderBy(m => m.DevicePath);

        Assert.Equal(
            active.Select(m => (m.DevicePath, m.Name, m.Position, m.Resolution, m.Refresh, m.Rotation)),
            captured.Select(m => (m.DevicePath, m.FriendlyName, (PixelPoint?)m.Position, (PixelSize?)m.Resolution,
                (Rational?)m.Refresh, (DisplayRotation?)m.Rotation)));
    }

    [Fact]
    public void Rechaza_las_pantallas_duplicadas_e_indica_cuales_son()
    {
        var snapshot = SyntheticSnapshot.Create(2, 2);
        var firstSource = snapshot.Paths.First(p => p.IsActive).Source;
        snapshot = snapshot with
        {
            Paths = snapshot.Paths.Select(p => p.IsActive ? p with { Source = firstSource } : p).ToList(),
        };

        var exception = Assert.Throws<ProfileException>(() => ProfileCapture.FromSnapshot(snapshot));

        Assert.Contains("duplicadas", exception.Message);
        Assert.Contains("Monitor 1 y Monitor 2", exception.Message);
    }

    [Fact]
    public void Rechaza_una_configuracion_sin_monitores_activos() =>
        Assert.Throws<ProfileException>(() => ProfileCapture.FromSnapshot(SyntheticSnapshot.Create(2, 0)));
}
