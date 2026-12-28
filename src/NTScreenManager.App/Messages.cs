using System.Windows;

namespace NTScreenManager.App;

internal static class Messages
{
    private const string Title = "NTScreenManager";

    public static void ShowError(string message) =>
        System.Windows.MessageBox.Show(message, Title, MessageBoxButton.OK, MessageBoxImage.Warning);

    public static bool Ask(Window owner, string question) => System.Windows.MessageBox.Show(
        owner, question, Title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
}
