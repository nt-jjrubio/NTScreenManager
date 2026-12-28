using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.Cli;

/// <summary>Acceso a las pantallas y a los datos guardados, común a todos los comandos.</summary>
internal sealed class AppData
{
    public AppData() => Switcher = new DisplaySwitcher(Api, Profiles, Layouts, Warn);

    public IDisplayApi Api { get; } = new CcdDisplayApi();

    public ProfileStore Profiles { get; } = new(ProfileStore.DefaultPath, WarnCorrupt);

    public LayoutStore Layouts { get; } = new(LayoutStore.DefaultPath, WarnCorrupt);

    public DisplaySwitcher Switcher { get; }

    private static void Warn(string message) => Console.Error.WriteLine($"Aviso: {message}");

    private static void WarnCorrupt(string backup) =>
        Warn($"un archivo de datos estaba dañado y se empieza de cero. Se ha conservado en {backup}");
}
