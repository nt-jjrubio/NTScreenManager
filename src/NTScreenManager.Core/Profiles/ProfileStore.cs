using System.Text.Json;

namespace NTScreenManager.Core.Profiles;

/// <summary>Guarda los perfiles en un archivo JSON.</summary>
/// <param name="path">Ruta del archivo.</param>
/// <param name="onCorruptFile">
/// Aviso de que el archivo no se podía leer. Recibe la ruta de la copia donde se ha conservado.
/// </param>
public sealed class ProfileStore(string path, Action<string> onCorruptFile)
{
    private readonly VersionedJsonFile<ProfileCollection> _file = new(
        path,
        "NTScreenManager.Profiles",
        Parse,
        profiles => new ProfileFile(VersionedJsonFile<ProfileCollection>.CurrentVersion, profiles.Items),
        () => new ProfileCollection(),
        onCorruptFile);

    /// <summary>Carpeta de datos del usuario.</summary>
    public static string DefaultDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NTScreenManager");

    public static string DefaultPath { get; } = Path.Combine(DefaultDirectory, "profiles.json");

    public ProfileCollection Load() => _file.Load();

    /// <summary>Lee, modifica y guarda en un solo paso, sin perder cambios hechos desde otra instancia.</summary>
    /// <remarks>Si <paramref name="change"/> falla, no se guarda nada.</remarks>
    public ProfileCollection Update(Action<ProfileCollection> change) => _file.Update(profiles =>
    {
        change(profiles);
        return true;
    });

    private static ProfileCollection Parse(byte[] json)
    {
        var file = JsonSerializer.Deserialize<ProfileFile>(json, VersionedJsonFile<ProfileCollection>.Options)!;
        if (file.Profiles.Any(profile => profile is null || profile.Monitors.Any(monitor => monitor is null)))
        {
            throw new InvalidFileContentException();
        }

        try
        {
            return new ProfileCollection(file.Profiles);
        }
        catch (ProfileException)
        {
            throw new InvalidFileContentException();
        }
    }

    private sealed record ProfileFile(int Version, IReadOnlyList<DisplayProfile> Profiles);
}
