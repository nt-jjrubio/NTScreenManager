using System.Windows;
using System.Windows.Threading;

namespace NTScreenManager.App;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstance;
    private TrayController? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new Mutex(initiallyOwned: false, @"Local\NTScreenManager.App", out var createdNew);
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        DispatcherUnhandledException += OnUnhandledException;
        _tray = new TrayController(Dispatcher);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }

    // Un fallo en una ventana no debe cerrar la aplicación: podría haber un cambio pendiente de revertir.
    private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        e.Handled = true;
        Messages.ShowError($"Error inesperado: {e.Exception.Message}");
    }
}
