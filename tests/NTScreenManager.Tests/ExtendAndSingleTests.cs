using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public class ExtendAndSingleTests
{
    private static readonly IReadOnlyList<ProfileMonitor> All = ProfileCapture.FromSnapshot(Fixture.Load("real-3-activos"));
    private static readonly ProfileMonitor OnlyActive = ProfileCapture.FromSnapshot(Fixture.Load("real-1-de-3-activo"))[0];

    private readonly FakeDisplayApi _api = new(Fixture.Load("real-1-de-3-activo"));
    private readonly LayoutCollection _layouts = new();
    private readonly ProfileCollection _profiles = new();
    private readonly ProfileApplier _applier;

    public ExtendAndSingleTests() => _applier = new ProfileApplier(_api);

    private static ProfileMonitor TurnedOff => All.First(m => m.DevicePath != OnlyActive.DevicePath);

    private void AssertCurrent(params IReadOnlyList<ProfileMonitor> expected) =>
        Assert.Empty(ProfileComparer.FindDifferences(expected, ProfileCapture.FromSnapshot(_api.Current)));

    private DisplayState Detect() => DisplayState.Detect(_api.Current, _layouts, _profiles);

    // --- Extender

    [Fact]
    public void Extender_restaura_la_disposicion_guardada()
    {
        _layouts.Remember(All);

        Assert.True(_applier.Apply(_applier.PrepareExtend(_layouts), differences => differences.Count == 0));

        AssertCurrent(All);
        Assert.DoesNotContain("extender", _api.Calls);
    }

    [Fact]
    public void Extender_sin_disposicion_guardada_deja_que_la_elija_Windows()
    {
        // Una disposición de otra combinación de monitores no sirve.
        _layouts.Remember(All.Take(2).ToList());
        _api.Extend = _ => Fixture.Load("real-3-activos");

        Assert.True(_applier.Apply(_applier.PrepareExtend(_layouts), _ => true));

        Assert.Equal(["validar extender", "extender"], _api.Calls);
        AssertCurrent(All);
    }

    [Fact]
    public void Si_Windows_deja_algun_monitor_apagado_al_extender_se_revierte_sin_preguntar()
    {
        _api.Extend = _ => Fixture.Load("real-2-de-3-activos");
        var change = _applier.PrepareExtend(_layouts);

        Assert.Throws<ProfileException>(() => _applier.Apply(change, _ => throw new InvalidOperationException()));

        AssertCurrent(OnlyActive);
    }

    [Fact]
    public void Si_la_grafica_no_tiene_sources_para_todos_extender_no_cambia_nada()
    {
        var snapshot = SyntheticSnapshot.Create(3, 1);
        var api = new FakeDisplayApi(snapshot with { Paths = snapshot.Paths.Where(p => p.Source.Id < 2).ToList() });

        Assert.Throws<ProfileException>(() => new ProfileApplier(api).PrepareExtend(_layouts));

        Assert.Empty(api.Calls);
    }

    [Fact]
    public void Extender_con_todos_activos_no_hace_nada_pero_deshace_el_modo_espejo()
    {
        var extended = SyntheticSnapshot.Create(2, 2);

        Assert.True(new ProfileApplier(new FakeDisplayApi(extended)).PrepareExtend(_layouts).AlreadyActive);
        Assert.False(new ProfileApplier(new FakeDisplayApi(SyntheticSnapshot.Mirror(extended)))
            .PrepareExtend(_layouts).AlreadyActive);
    }

    // --- Solo un monitor

    [Fact]
    public void Solo_usa_el_modo_de_la_disposicion_guardada_en_el_origen()
    {
        _layouts.Remember(All);
        _profiles.Add("Otro modo", [TurnedOff with { Rotation = DisplayRotation.Rotate180 }]);

        _applier.Apply(_applier.PrepareSingle(TurnedOff.DevicePath, _layouts, _profiles), _ => true);

        AssertCurrent(TurnedOff with { Position = new PixelPoint(0, 0) });
    }

    [Fact]
    public void Solo_sin_disposicion_usa_un_perfil()
    {
        var rotated = TurnedOff with { Rotation = DisplayRotation.Rotate180 };
        _profiles.Add("Otro modo", [rotated]);

        _applier.Apply(_applier.PrepareSingle(TurnedOff.DevicePath, _layouts, _profiles), _ => true);

        AssertCurrent(rotated with { Position = new PixelPoint(0, 0) });
    }

    [Fact]
    public void Solo_sin_ningun_modo_conocido_deja_que_lo_elija_Windows()
    {
        var change = _applier.PrepareSingle(TurnedOff.DevicePath, _layouts, _profiles);

        Assert.Null(change.Expected);
        Assert.True(change.AllowChanges);
        Assert.Empty(change.Configuration!.Modes);
        Assert.Equal(DisplayPath.NoMode, Assert.Single(change.Configuration.Paths).Target.ModeIndex);
        Assert.Equal(["validar con cambios"], _api.Calls);
    }

    [Fact]
    public void Solo_con_un_monitor_desconectado_no_cambia_nada()
    {
        _profiles.Add("Con el ausente", [OnlyActive with { DevicePath = "ausente" }]);

        Assert.Throws<ProfileException>(() => _applier.PrepareSingle("ausente", _layouts, _profiles));
        Assert.Throws<ProfileException>(() => _applier.PrepareSingle("desconocido", _layouts, _profiles));

        Assert.Empty(_api.Calls);
    }

    // --- Estado actual

    [Fact]
    public void Detecta_extendido_solo_y_personalizado()
    {
        _layouts.Remember(All);
        Assert.Equal(DisplayStateKind.Single, Detect().Kind);
        Assert.Equal(OnlyActive.DevicePath, Detect().DevicePath);

        _applier.Apply(_applier.PrepareExtend(_layouts), _ => true);
        Assert.Equal(DisplayStateKind.Extended, Detect().Kind);

        _applier.Apply(_applier.Prepare(All.Where(m => m != TurnedOff).ToList()), _ => true);
        Assert.Equal(DisplayStateKind.Custom, Detect().Kind);
    }

    [Fact]
    public void El_perfil_tiene_prioridad_sobre_extendido_y_solo()
    {
        var single = _profiles.Add("Uno", [OnlyActive]);
        _layouts.Remember(All);
        Assert.Equal(new DisplayState(DisplayStateKind.Profile, single.Id, Name: "Uno"), Detect());

        _profiles.Add("Todos", All);
        _applier.Apply(_applier.PrepareExtend(_layouts), _ => true);
        Assert.Equal("Todos", Detect().Name);
    }

    [Fact]
    public void Los_mismos_monitores_con_otra_disposicion_no_son_el_mismo_estado()
    {
        _profiles.Add("Girado", [OnlyActive with { Rotation = DisplayRotation.Rotate90 }]);
        _layouts.Remember(All.Select(m => m.DevicePath == OnlyActive.DevicePath
            ? m with { Refresh = new Rational(60, 1) }
            : m).ToList());

        Assert.Equal(DisplayStateKind.Custom, Detect().Kind);
    }

    [Fact]
    public void Las_pantallas_duplicadas_son_un_estado_personalizado() => Assert.Equal(
        DisplayStateKind.Custom,
        DisplayState.Detect(SyntheticSnapshot.Mirror(SyntheticSnapshot.Create(2, 2)), _layouts, _profiles).Kind);
}
