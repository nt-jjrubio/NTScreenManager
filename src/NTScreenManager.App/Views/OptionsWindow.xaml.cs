using System.Windows;
using NTScreenManager.Core.Integration;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.App.Views;

/// <summary>Las opciones se guardan al cambiarlas.</summary>
public partial class OptionsWindow : Window
{
    private readonly SettingsStore _store;
    private readonly AutoStart _autoStart;

    // Mientras se cargan los valores guardados, los cambios de las casillas no son del usuario.
    private bool _loading = true;

    public OptionsWindow(SettingsStore store, AutoStart autoStart)
    {
        InitializeComponent();
        _store = store;
        _autoStart = autoStart;
        Loaded += async (_, _) => await LoadAsync();
    }

    private async void OnAlwaysConfirmChanged(object sender, RoutedEventArgs e)
    {
        var value = AlwaysConfirmBox.IsChecked == true;
        await SaveAsync(() => _store.Update(settings => settings.AlwaysConfirm = value));
    }

    private async void OnAutoStartChanged(object sender, RoutedEventArgs e)
    {
        var value = AutoStartBox.IsChecked == true;
        await SaveAsync(() => _autoStart.SetEnabled(value));
    }

    private async Task LoadAsync()
    {
        _loading = true;
        try
        {
            var (settings, autoStart) = await Task.Run(() => (_store.Load(), _autoStart.IsEnabled()));
            AlwaysConfirmBox.IsChecked = settings.AlwaysConfirm;
            AutoStartBox.IsChecked = autoStart;
            AlwaysConfirmBox.IsEnabled = AutoStartBox.IsEnabled = true;
        }
        catch (Exception ex) when (TrayController.IsExpected(ex))
        {
            Messages.ShowError(ex);
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task SaveAsync(Action save)
    {
        if (_loading)
        {
            return;
        }

        try
        {
            await Task.Run(save);
        }
        catch (Exception ex) when (TrayController.IsExpected(ex))
        {
            Messages.ShowError(ex);

            // No se ha guardado: las casillas deben mostrar lo que hay de verdad.
            await LoadAsync();
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
