using System.Windows;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.App.Views;

/// <summary>Pide un nombre y ejecuta la acción. Si la acción lo rechaza, muestra el motivo y sigue abierta.</summary>
public partial class NameDialog : Window
{
    private readonly Action<string> _save;

    /// <param name="save">Se ejecuta fuera del hilo de la interfaz.</param>
    public NameDialog(string title, string prompt, string initialName, Action<string> save)
    {
        InitializeComponent();
        _save = save;
        Title = title;
        PromptText.Text = prompt;
        NameBox.Text = initialName;
        Loaded += (_, _) =>
        {
            NameBox.Focus();
            NameBox.SelectAll();
        };
    }

    /// <summary>Guarda la configuración actual de las pantallas como un perfil nuevo.</summary>
    /// <param name="created">Recibe el id del perfil, fuera del hilo de la interfaz.</param>
    public static NameDialog ForNewProfile(ProfileStore store, DisplaySwitcher switcher, Action<Guid>? created = null) => new(
        "Guardar perfil",
        "Guarda la configuración actual de las pantallas con este nombre:",
        "",
        name =>
        {
            var monitors = switcher.CaptureCurrent();
            var id = Guid.Empty;
            store.Update(profiles => id = profiles.Add(name, monitors).Id);
            created?.Invoke(id);
        });

    private async void OnAccept(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text;
        AcceptButton.IsEnabled = false;
        try
        {
            await Task.Run(() => _save(name));
            Close();
        }
        catch (Exception ex) when (TrayController.IsExpected(ex))
        {
            ErrorText.Text = ex.Message;
            ErrorText.Visibility = Visibility.Visible;
            NameBox.Focus();
        }
        finally
        {
            AcceptButton.IsEnabled = true;
        }
    }

    private void OnCancel(object sender, RoutedEventArgs e) => Close();
}
