using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.Cli;

/// <summary>Acceso a las pantallas y a los datos guardados, común a todos los comandos.</summary>
internal sealed class AppData
{
    public IDisplayApi Api { get; } = new CcdDisplayApi();

    public ProfileStore Profiles { get; } = new(ProfileStore.DefaultPath, WarnCorrupt);

    public LayoutStore Layouts { get; } = new(LayoutStore.DefaultPath, WarnCorrupt);

    /// <summary>Recuerda la disposición si todos los monitores están activos. Un fallo aquí no impide lo demás.</summary>
    public void RememberLayout()
    {
        try
        {
            Layouts.RememberCurrent(Api);
        }
        catch (Exception ex) when (ex is ProfileException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Aviso: no se ha podido guardar la disposición actual. {ex.Message}");
        }
    }

    private static void WarnCorrupt(string backup) => Console.Error.WriteLine(
        $"Aviso: un archivo de datos estaba dañado y se empieza de cero. Se ha conservado en {backup}");
}
