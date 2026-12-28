using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using NTScreenManager.App.Views;
using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;
using Forms = System.Windows.Forms;

namespace NTScreenManager.App;

/// <summary>Icono de la bandeja. Abre las ventanas y lanza los cambios fuera del hilo de la interfaz.</summary>
internal sealed class TrayController : IDisposable
{
    private readonly Dispatcher _dispatcher;
    private readonly Forms.NotifyIcon _icon;
    private readonly ProfileStore _profiles;
    private readonly SettingsStore _settings;
    private readonly DisplaySwitcher _switcher;
    private readonly DispatcherTimer _refreshDelay;

    private SelectorWindow? _selector;
    private long _selectorClosedAt;
    private ConfirmationWindow? _confirmation;
    private Window? _dialog;
    private Task _switching = Task.CompletedTask;

    public TrayController(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _profiles = new ProfileStore(ProfileStore.DefaultPath, WarnCorrupt);
        _settings = new SettingsStore(SettingsStore.DefaultPath, WarnCorrupt);
        _switcher = new DisplaySwitcher(
            new CcdDisplayApi(), _profiles, new LayoutStore(LayoutStore.DefaultPath, WarnCorrupt), Warn);

        Forms.Application.EnableVisualStyles();
        Forms.Application.SetColorMode(Forms.SystemColorMode.System);

        _icon = new Forms.NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "NTScreenManager",
            ContextMenuStrip = CreateMenu(),
            Visible = true,
        };
        _icon.MouseClick += OnIconClick;

        // Un cambio de pantallas genera varios avisos seguidos: se espera a que terminen.
        _refreshDelay = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(500) };
        _refreshDelay.Tick += OnRefresh;
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
        _refreshDelay.Start();
    }

    public void Dispose()
    {
        // SystemEvents es estático: sin esto retendría el objeto.
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _refreshDelay.Stop();
        _icon.Visible = false;
        _icon.ContextMenuStrip?.Dispose();
        _icon.Dispose();
    }

    private static System.Drawing.Icon LoadIcon()
    {
        using var stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico")).Stream;
        return new System.Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
    }

    private Forms.ContextMenuStrip CreateMenu()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Guardar perfil…", null, (_, _) => ShowDialog(CreateSaveDialog));
        menu.Items.Add("Gestionar perfiles…", null, (_, _) => ShowDialog(() => new ProfilesWindow(_profiles, _switcher)));
        menu.Items.Add("Opciones…", null, (_, _) => ShowDialog(() => new OptionsWindow(_settings)));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Salir", null, async (_, _) => await ExitAsync());
        return menu;
    }

    private NameDialog CreateSaveDialog() => new(
        "Guardar perfil",
        "Guarda la configuración actual de las pantallas con este nombre:",
        "",
        name =>
        {
            var monitors = _switcher.CaptureCurrent();
            _profiles.Update(profiles => profiles.Add(name, monitors));
        });

    /// <summary>Abre una ventana o, si ya hay una abierta, la trae delante.</summary>
    private void ShowDialog(Func<Window> create)
    {
        if (_dialog is null)
        {
            _dialog = create();
            _dialog.Closed += (_, _) => _dialog = null;
            _dialog.Show();
        }

        _dialog.Activate();
    }

    private async void OnIconClick(object? sender, Forms.MouseEventArgs e)
    {
        // El propio clic en el icono cierra la ventana abierta: no hay que volver a abrirla.
        var justClosed = Stopwatch.GetElapsedTime(_selectorClosedAt) < TimeSpan.FromMilliseconds(300);
        if (e.Button != Forms.MouseButtons.Left || _selector is not null || justClosed)
        {
            return;
        }

        if (!_switching.IsCompleted)
        {
            _confirmation?.Activate();
            return;
        }

        var cursor = Forms.Cursor.Position;
        await GuardAsync(async () =>
        {
            var menu = await Task.Run(_switcher.ReadMenu);
            if (_selector is not null)
            {
                return;
            }

            var selector = new SelectorWindow(menu);
            selector.Chosen += (_, target) => Switch(target);
            selector.Closed += (_, _) =>
            {
                _selector = null;
                _selectorClosedAt = Stopwatch.GetTimestamp();
            };
            _selector = selector;
            selector.ShowNear(cursor);
        });
    }

    private void Switch(DisplayTarget target)
    {
        if (_switching.IsCompleted)
        {
            _switching = GuardAsync(() => Task.Run(
                () => _switcher.Switch(target, _settings.Load().AlwaysConfirm, AskConfirmation)));
        }
    }

    /// <summary>Se ejecuta en el hilo del cambio y lo bloquea hasta que hay respuesta.</summary>
    private bool AskConfirmation(ConfirmationRequest request)
    {
        var answer = new TaskCompletionSource<bool>();
        _dispatcher.InvokeAsync(() =>
        {
            try
            {
                _confirmation = new ConfirmationWindow(request);
                _confirmation.Closed += (_, _) =>
                {
                    answer.TrySetResult(_confirmation.Accepted);
                    _confirmation = null;
                };
                _confirmation.ShowOnPrimary();
            }
            catch (Exception ex)
            {
                answer.TrySetException(ex);
            }
        });

        // Si la interfaz se bloquea, la cuenta atrás de la ventana no avanza: este límite revierte igualmente.
        return answer.Task.Wait(ConfirmationWindow.Timeout + TimeSpan.FromSeconds(3)) && answer.Task.Result;
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) => _dispatcher.InvokeAsync(() =>
    {
        _refreshDelay.Stop();
        _refreshDelay.Start();
    });

    private async void OnRefresh(object? sender, EventArgs e)
    {
        _refreshDelay.Stop();
        try
        {
            var menu = await Task.Run(_switcher.ReadMenu);
            _icon.Text = ToolTipText(menu.Current);
            _selector?.Update(menu);
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            // Nadie ha pedido nada: si el problema sigue, se verá al abrir la ventana.
            _icon.Text = "NTScreenManager";
        }
    }

    private static string ToolTipText(DisplayState state)
    {
        const int maxLength = 127; // límite de NotifyIcon.Text
        var text = state.Kind switch
        {
            DisplayStateKind.Profile => $"NTScreenManager: {state.Name}",
            DisplayStateKind.Extended => "NTScreenManager: extendido",
            DisplayStateKind.Single => $"NTScreenManager: solo {state.Name}",
            _ => "NTScreenManager",
        };
        return text.Length <= maxLength ? text : text[..maxLength];
    }

    private async Task ExitAsync()
    {
        // Salir con un cambio sin confirmar equivale a no confirmarlo: antes de cerrar hay que revertir.
        _confirmation?.Close();
        await _switching;
        System.Windows.Application.Current.Shutdown();
    }

    private static async Task GuardAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            Messages.ShowError(ex.Message);
        }
    }

    internal static bool IsExpected(Exception ex) =>
        ex is DisplayApiException or ProfileException or IOException or UnauthorizedAccessException;

    private void WarnCorrupt(string backup) =>
        Warn($"Un archivo de datos estaba dañado y se empieza de cero. Se ha conservado en {backup}");

    private void Warn(string message) => _dispatcher.InvokeAsync(
        () => _icon.ShowBalloonTip(10_000, "NTScreenManager", message, Forms.ToolTipIcon.Warning));
}
