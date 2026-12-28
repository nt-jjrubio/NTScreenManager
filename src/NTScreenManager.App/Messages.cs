using System.Windows;

namespace NTScreenManager.App;

internal static class Messages
{
    private const string Title = "NTScreenManager";

    /// <summary>Anota el error en el registro y lo muestra.</summary>
    public static void ShowError(Exception exception)
    {
        App.Log.Write(exception);
        var message = TrayController.IsExpected(exception) ? exception.Message : $"Error inesperado: {exception.Message}";
        System.Windows.MessageBox.Show(message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public static bool Ask(Window owner, string question) => System.Windows.MessageBox.Show(
        owner, question, Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
}
