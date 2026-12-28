using System.Windows;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.App.Views;

/// <summary>Las opciones se guardan al cambiarlas.</summary>
public partial class OptionsWindow : Window
{
    private readonly SettingsStore _store;

    public OptionsWindow(SettingsStore store)
    {
        InitializeComponent();
        _store = store;
        Loaded += async (_, _) => await RunAsync(_store.Load);
    }

    private async void OnAlwaysConfirmChanged(object sender, RoutedEventArgs e)
    {
        // Desactivada mientras se carga el valor guardado: ese cambio no es del usuario.
        if (!AlwaysConfirmBox.IsEnabled)
        {
            return;
        }

        var value = AlwaysConfirmBox.IsChecked == true;
        await RunAsync(() => _store.Update(settings => settings.AlwaysConfirm = value));
    }

    private async Task RunAsync(Func<AppSettings> action)
    {
        try
        {
            var settings = await Task.Run(action);
            AlwaysConfirmBox.IsChecked = settings.AlwaysConfirm;
            AlwaysConfirmBox.IsEnabled = true;
        }
        catch (Exception ex) when (TrayController.IsExpected(ex))
        {
            Messages.ShowError(ex.Message);
        }
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();
}
