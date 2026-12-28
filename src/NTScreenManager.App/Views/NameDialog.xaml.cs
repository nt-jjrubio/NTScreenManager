using System.Windows;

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
