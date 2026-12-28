using System.Windows;

namespace NTScreenManager.App;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Sin icono de bandeja (fase 5) no habría forma de cerrar la aplicación.
        Shutdown();
    }
}
