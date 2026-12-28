using System.Text.Json;

namespace NTScreenManager.Core.Profiles;

public sealed class AppSettings
{
    /// <summary>Pedir confirmación en todos los cambios, no solo la primera vez que se usa un perfil.</summary>
    public bool AlwaysConfirm { get; set; }
}

/// <summary>Guarda las opciones en un archivo JSON.</summary>
/// <param name="path">Ruta del archivo.</param>
/// <param name="onCorruptFile">
/// Aviso de que el archivo no se podía leer. Recibe la ruta de la copia donde se ha conservado.
/// </param>
public sealed class SettingsStore(string path, Action<string> onCorruptFile)
{
    private readonly VersionedJsonFile<AppSettings> _file = new(
        path,
        "NTScreenManager.Settings",
        json => JsonSerializer.Deserialize<SettingsFile>(json, VersionedJsonFile<AppSettings>.Options)!.Settings,
        settings => new SettingsFile(VersionedJsonFile<AppSettings>.CurrentVersion, settings),
        () => new AppSettings(),
        onCorruptFile);

    public static string DefaultPath { get; } = Path.Combine(ProfileStore.DefaultDirectory, "settings.json");

    public AppSettings Load() => _file.Load();

    public AppSettings Update(Action<AppSettings> change) => _file.Update(settings =>
    {
        change(settings);
        return true;
    });

    private sealed record SettingsFile(int Version, AppSettings Settings);
}
