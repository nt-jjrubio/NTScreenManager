using System.Windows;
using System.Windows.Threading;
using NTScreenManager.Core.Integration;

namespace NTScreenManager.App;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstance;
    private TrayController? _tray;

    internal static ErrorLog Log { get; } = new(ErrorLog.DefaultDirectory);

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
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Log.Write($"Cierre inesperado: {args.ExceptionObject}");
        TaskScheduler.UnobservedTaskException += (_, args) => Log.Write(args.Exception);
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
        Messages.ShowError(e.Exception);
    }
}
