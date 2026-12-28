using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.App.Views;

/// <summary>Pregunta con cuenta atrás. Cerrarla de cualquier forma que no sea «Conservar» revierte.</summary>
public partial class ConfirmationWindow : Window
{
    private readonly Stopwatch _elapsed = Stopwatch.StartNew();
    private readonly DispatcherTimer _timer;

    public ConfirmationWindow(ConfirmationRequest request)
    {
        InitializeComponent();

        if (request.ChosenByWindows)
        {
            ChosenByWindowsText.Visibility = Visibility.Visible;
        }

        if (request.Differences.Count > 0)
        {
            DifferencesText.Text = string.Join(Environment.NewLine, request.Differences);
            DifferencesPanel.Visibility = Visibility.Visible;
        }

        UpdateCountdown();
        _timer = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher) { Interval = TimeSpan.FromMilliseconds(200) };
        _timer.Tick += (_, _) => UpdateCountdown();
        _timer.Start();
        Closed += (_, _) => _timer.Stop();
    }

    public static TimeSpan Timeout { get; } = TimeSpan.FromSeconds(15);

    public bool Accepted { get; private set; }

    public void ShowOnPrimary()
    {
        Show();
        WindowPlacement.CenterOnPrimary(this);
        Activate();

        // Si no se ve la pantalla, una tecla pulsada sin querer no debe confirmar.
        RevertButton.Focus();
    }

    private void UpdateCountdown()
    {
        var remaining = (int)Math.Ceiling((Timeout - _elapsed.Elapsed).TotalSeconds);
        if (remaining <= 0)
        {
            Close();
            return;
        }

        CountdownText.Text = remaining == 1
            ? "Se volverá a la configuración anterior en 1 segundo."
            : $"Se volverá a la configuración anterior en {remaining} segundos.";
    }

    private void OnAccept(object sender, RoutedEventArgs e)
    {
        Accepted = true;
        Close();
    }

    private void OnRevert(object sender, RoutedEventArgs e) => Close();
}
