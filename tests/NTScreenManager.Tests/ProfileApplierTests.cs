using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public class ProfileApplierTests
{
    private const int GenFailure = 31;

    private readonly FakeDisplayApi _api = new(Fixture.Load("real-3-activos"));
    private readonly ProfileApplier _applier;
    private readonly IReadOnlyList<ProfileMonitor> _original = ProfileCapture.FromSnapshot(Fixture.Load("real-3-activos"));
    private readonly IReadOnlyList<ProfileMonitor> _single = ProfileCapture.FromSnapshot(Fixture.Load("real-1-de-3-activo"));

    public ProfileApplierTests() => _applier = new ProfileApplier(_api);

    private void AssertCurrent(IReadOnlyList<ProfileMonitor> expected) =>
        Assert.Empty(ProfileComparer.FindDifferences(expected, ProfileCapture.FromSnapshot(_api.Current)));

    [Fact]
    public void Valida_y_aplica_una_sola_vez_y_no_revierte_si_se_confirma()
    {
        IReadOnlyList<string>? differences = null;

        var confirmed = _applier.Apply(_applier.Prepare(_single), d => { differences = d; return true; });

        Assert.True(confirmed);
        Assert.Empty(differences!);
        Assert.Equal(["validar", "aplicar"], _api.Calls);
        AssertCurrent(_single);
    }

    [Fact]
    public void Sin_confirmar_vuelve_a_la_configuracion_anterior()
    {
        Assert.False(_applier.Apply(_applier.Prepare(_single), _ => false));

        Assert.Equal(["validar", "aplicar", "validar", "aplicar"], _api.Calls);
        AssertCurrent(_original);
    }

    [Fact]
    public void Si_falla_la_confirmacion_tambien_revierte()
    {
        Assert.Throws<InvalidOperationException>(() =>
            _applier.Apply(_applier.Prepare(_single), _ => throw new InvalidOperationException()));

        AssertCurrent(_original);
    }

    [Fact]
    public void Si_no_se_puede_leer_el_resultado_tambien_revierte()
    {
        var change = _applier.Prepare(_single);
        _api.BeforeQuery = () => throw new DisplayApiException("QueryDisplayConfig", GenFailure);

        Assert.Throws<DisplayApiException>(() => _applier.Apply(change, _ => true));

        AssertCurrent(_original);
    }

    [Fact]
    public void Si_no_se_puede_revertir_usa_la_configuracion_guardada_por_Windows()
    {
        var change = _applier.Prepare(_single);
        _api.ValidationError = (_, _) => GenFailure;

        _applier.Apply(change, _ => false);

        Assert.Equal("restaurar la de Windows", _api.Calls[^1]);
    }

    [Fact]
    public void Si_Windows_rechaza_el_perfil_no_se_aplica_nada()
    {
        _api.ValidationError = (_, _) => GenFailure;

        var exception = Assert.Throws<DisplayApiException>(() => _applier.Prepare(_single));

        Assert.Contains("La gráfica no admite", exception.Message);
        Assert.Equal(["validar", "validar con cambios"], _api.Calls);
        AssertCurrent(_original);
    }

    [Fact]
    public void Si_falla_la_validacion_exacta_permite_cambios_y_avisa_de_ellos()
    {
        _api.ValidationError = (_, allowChanges) => allowChanges ? 0 : GenFailure;
        _api.Adjust = c => c with
        {
            Modes = c.Modes.Select(m => m.Source is null ? m : m with
            {
                Source = m.Source with { Resolution = new PixelSize(1280, 720) },
            }).ToList(),
        };
        IReadOnlyList<string> differences = [];

        var change = _applier.Prepare(_single);
        _applier.Apply(change, d => { differences = d; return true; });

        Assert.True(change.AllowChanges);
        Assert.Contains("resolución 1280 x 720 en lugar de 2560 x 1440", Assert.Single(differences));
    }

    [Fact]
    public void Con_un_monitor_ausente_ni_siquiera_se_valida()
    {
        var missing = _single[0] with { DevicePath = "otro" };

        Assert.Throws<ProfileException>(() => _applier.Prepare([.. _single, missing]));

        Assert.Empty(_api.Calls);
    }

    [Fact]
    public void Detecta_que_el_perfil_ya_esta_activo()
    {
        Assert.True(_applier.Prepare(_original).AlreadyActive);
        Assert.False(_applier.Prepare(_single).AlreadyActive);
    }

    [Fact]
    public void En_escritorio_remoto_da_un_error_claro()
    {
        var api = new FakeDisplayApi(Fixture.Load("real-3-activos")) { IsRemoteSession = true };

        var exception = Assert.Throws<ProfileException>(() => new ProfileApplier(api).Prepare(_single));

        Assert.Contains("escritorio remoto", exception.Message);
        Assert.Empty(api.Calls);
    }

    [Fact]
    public void Compara_la_disposicion_completa()
    {
        var monitor = _single[0];
        var changed = monitor with
        {
            Position = new PixelPoint(5, 0),
            Rotation = DisplayRotation.Rotate90,
            Refresh = new Rational(60, 1),
        };

        Assert.Equal(3, ProfileComparer.FindDifferences([monitor], [changed]).Count);
        Assert.Contains(ProfileComparer.FindDifferences(_single, _original), d => d.Contains("está encendido"));
        Assert.Contains(ProfileComparer.FindDifferences(_original, _single), d => d.Contains("está apagado"));
        Assert.Empty(ProfileComparer.FindDifferences(
            [monitor with { Refresh = new Rational(120, 1) }], [monitor with { Refresh = new Rational(240, 2) }]));
    }
}
