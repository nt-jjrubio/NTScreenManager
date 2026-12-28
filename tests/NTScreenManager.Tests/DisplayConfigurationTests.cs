using NTScreenManager.Core.Displays;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public class DisplayConfigurationTests
{
    [Fact]
    public void Solo_incluye_rutas_activas_y_sus_modos()
    {
        var snapshot = Fixture.Load("real-3-activos");

        var configuration = DisplayConfiguration.FromActivePaths(snapshot);

        Assert.Equal(3, configuration.Paths.Count);
        Assert.Equal(6, configuration.Modes.Count);
        foreach (var path in configuration.Paths)
        {
            Assert.Equal(path.Source.Id, configuration.Modes[(int)path.Source.ModeIndex].Id);
            Assert.NotNull(configuration.Modes[(int)path.Source.ModeIndex].Source);
            Assert.Equal(path.Target.Id, configuration.Modes[(int)path.Target.ModeIndex].Id);
            Assert.NotNull(configuration.Modes[(int)path.Target.ModeIndex].Target);
        }
    }

    [Fact]
    public void Aplicar_o_validar_sin_monitores_activos_se_rechaza_antes_de_llamar_a_Windows()
    {
        var empty = new DisplayConfiguration([], []);

        Assert.Throws<ArgumentException>(() => new CcdDisplayApi().Validate(empty, allowChanges: false));
        Assert.Throws<ArgumentException>(() => new CcdDisplayApi().Apply(empty, allowChanges: false));
    }
}
