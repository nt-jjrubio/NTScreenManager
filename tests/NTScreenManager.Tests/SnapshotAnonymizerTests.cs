using System.Text.Json;
using NTScreenManager.Core.Displays;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public class SnapshotAnonymizerTests
{
    [Fact]
    public void Quita_rutas_nombres_y_adaptadores_y_conserva_la_estructura()
    {
        var original = SyntheticSnapshot.Create(2, 1);
        original = original with
        {
            TargetNames = original.TargetNames.Select(n => n with { FriendlyName = "SECRETO", DevicePath = "SECRETO" }).ToList(),
        };

        var anonymous = SnapshotAnonymizer.Anonymize(original);

        Assert.DoesNotContain("SECRETO", JsonSerializer.Serialize(anonymous, DisplayJson.Options));
        var monitors = MonitorInfo.FromSnapshot(anonymous);
        Assert.Equal(2, monitors.Select(m => m.DevicePath).Distinct().Count());
        Assert.Equal(1, monitors.Count(m => m.IsActive));
    }
}
