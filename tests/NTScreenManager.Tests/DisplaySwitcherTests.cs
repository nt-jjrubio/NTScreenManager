using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;
using NTScreenManager.Tests.Fixtures;

namespace NTScreenManager.Tests;

public sealed class DisplaySwitcherTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"ntscreenmanager-tests-{Guid.NewGuid():N}");
    private readonly string _lockName = $"NTScreenManager.Tests.{Guid.NewGuid():N}";
    private readonly List<string> _warnings = [];
    private readonly FakeDisplayApi _api = new(Fixture.Load("real-3-activos"));
    private readonly ProfileStore _profiles;
    private readonly LayoutStore _layouts;
    private readonly DisplaySwitcher _switcher;
    private readonly DisplayTarget _single;
    private int _questions;

    public DisplaySwitcherTests()
    {
        _profiles = new ProfileStore(Path.Combine(_directory, "profiles.json"), _warnings.Add);
        _layouts = new LayoutStore(Path.Combine(_directory, "layouts.json"), _warnings.Add);
        _switcher = new DisplaySwitcher(_api, _profiles, _layouts, _warnings.Add, _lockName);

        var saved = _profiles.Update(p => p.Add("Uno", ProfileCapture.FromSnapshot(Fixture.Load("real-1-de-3-activo"))));
        _single = new DisplayTarget.Profile(saved.Items[0].Id);
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    private SwitchResult Switch(DisplayTarget target, bool answer = true, bool alwaysConfirm = false) =>
        _switcher.Switch(target, alwaysConfirm, _ =>
        {
            _questions++;
            return answer;
        });

    [Fact]
    public void Solo_pregunta_la_primera_vez_que_se_usa_un_perfil()
    {
        Assert.Equal(SwitchResult.Applied, Switch(_single));
        Assert.Equal(1, _questions);

        Assert.Equal(SwitchResult.Applied, Switch(new DisplayTarget.Extend()));
        Assert.Equal(SwitchResult.Applied, Switch(_single));
        Assert.Equal(1, _questions);

        Switch(new DisplayTarget.Extend());
        Switch(_single, alwaysConfirm: true);
        Assert.Equal(2, _questions);
    }

    [Fact]
    public void Vuelve_a_preguntar_si_el_perfil_se_ha_sobrescrito()
    {
        Switch(_single);
        Switch(new DisplayTarget.Extend());
        _profiles.Update(p => p.Overwrite(p.Items[0].Id, p.Items[0].Monitors));

        Switch(_single);

        Assert.Equal(2, _questions);
    }

    [Fact]
    public void Guarda_en_Windows_solo_despues_de_confirmar()
    {
        Assert.Equal(SwitchResult.Reverted, Switch(_single, answer: false));
        Assert.DoesNotContain("guardar en Windows", _api.Calls);
        Assert.False(_profiles.Load().Items[0].Confirmed);

        _switcher.Switch(_single, false, _ =>
        {
            Assert.DoesNotContain("guardar en Windows", _api.Calls);
            return true;
        });
        Assert.Equal("guardar en Windows", _api.Calls[^1]);
        Assert.True(_profiles.Load().Items[0].Confirmed);
    }

    [Fact]
    public void Si_Windows_no_guarda_el_cambio_se_avisa_pero_no_se_revierte()
    {
        _api.SaveError = 31;

        Assert.Equal(SwitchResult.Applied, Switch(_single));

        Assert.Contains("reiniciar", Assert.Single(_warnings));
        Assert.Single(ProfileCapture.FromSnapshot(_api.Current));
    }

    [Fact]
    public void Pregunta_si_la_disposicion_la_elige_Windows()
    {
        var api = new FakeDisplayApi(Fixture.Load("real-1-de-3-activo")) { Extend = _ => Fixture.Load("real-3-activos") };
        ConfirmationRequest? request = null;

        new DisplaySwitcher(api, _profiles, _layouts, _warnings.Add, _lockName)
            .Switch(new DisplayTarget.Extend(), false, r => { request = r; return true; });

        Assert.True(request!.ChosenByWindows);
    }

    [Fact]
    public void Pregunta_si_Windows_ha_cambiado_algo_aunque_el_perfil_este_confirmado()
    {
        Switch(_single);
        Switch(new DisplayTarget.Extend());
        _api.ValidationError = (_, allowChanges) => allowChanges ? 0 : 31;
        _api.Adjust = c => c with
        {
            Modes = c.Modes.Select(m => m.Source is null
                ? m : m with { Source = m.Source with { Resolution = new PixelSize(800, 600) } }).ToList(),
        };

        Switch(_single, answer: false);

        Assert.Equal(2, _questions);
    }

    [Fact]
    public void No_permite_dos_cambios_a_la_vez_ni_recuerda_una_disposicion_sin_confirmar()
    {
        _switcher.Switch(new DisplayTarget.Extend(), false, _ => true); // ya activo: solo recuerda la disposición
        var before = _layouts.Load().Items.Count;
        var other = new DisplaySwitcher(
            new FakeDisplayApi(SyntheticSnapshot.Create(2, 2)), _profiles, _layouts, _warnings.Add, _lockName);
        Exception? error = null;

        _switcher.Switch(_single, false, _ =>
        {
            // Desde otro hilo, como harían la App o la CLI.
            var thread = new Thread(() =>
            {
                other.RememberLayout();
                error = Record.Exception(() => other.Switch(new DisplayTarget.Extend(), false, _ => true));
            });
            thread.Start();
            thread.Join();
            return true;
        });

        Assert.Contains("en curso", Assert.IsType<ProfileException>(error).Message);
        Assert.Equal(before, _layouts.Load().Items.Count);
    }

    [Fact]
    public void El_menu_indica_lo_activo_y_los_monitores_que_faltan()
    {
        _profiles.Update(p => p.Add("Con ausente", [p.Items[0].Monitors[0] with { DevicePath = "x", FriendlyName = "Ausente" }]));

        var menu = _switcher.ReadMenu();

        Assert.Equal(DisplayStateKind.Extended, menu.Current.Kind);
        Assert.Empty(menu.Profiles[0].MissingMonitors);
        Assert.Equal(["Ausente"], menu.Profiles[1].MissingMonitors);
        Assert.Equal(3, menu.Monitors.Count);
        Assert.All(menu.Monitors, m => Assert.NotEqual("", m.Description));
    }

    [Fact]
    public void El_menu_numera_los_monitores_iguales_y_mantiene_el_orden()
    {
        static DisplaySnapshot Same(DisplaySnapshot s) =>
            s with { TargetNames = s.TargetNames.Select(n => n with { FriendlyName = "Igual" }).ToList() };
        static MenuState Menu(DisplaySnapshot s) => MenuState.Create(s, new LayoutCollection(), new ProfileCollection());

        var menu = Menu(Same(SyntheticSnapshot.Create(2, 2)));
        Assert.Equal(["Igual (1)", "Igual (2)"], menu.Monitors.Select(m => m.Label));

        var snapshot = SyntheticSnapshot.Create(3, 1);
        var reordered = snapshot with { Paths = snapshot.Paths.Reverse().ToList() };
        Assert.Equal(Menu(snapshot).Monitors, Menu(reordered).Monitors.AsEnumerable());
        Assert.Empty(Menu(SyntheticSnapshot.Create(1, 1)).Monitors);
    }

    [Fact]
    public void Las_opciones_se_conservan_y_por_defecto_no_se_pregunta_siempre()
    {
        var store = new SettingsStore(Path.Combine(_directory, "settings.json"), _warnings.Add);
        Assert.False(store.Load().AlwaysConfirm);

        store.Update(s => s.AlwaysConfirm = true);

        Assert.True(store.Load().AlwaysConfirm);
        Assert.Empty(_warnings);
    }
}
