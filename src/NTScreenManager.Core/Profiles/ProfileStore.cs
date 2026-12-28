using System.Text.Json;
using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>Guarda los perfiles en un archivo JSON.</summary>
/// <param name="path">Ruta del archivo.</param>
/// <param name="onCorruptFile">
/// Aviso de que el archivo no se podía leer. Recibe la ruta de la copia donde se ha conservado.
/// </param>
public sealed class ProfileStore(string path, Action<string> onCorruptFile)
{
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new(DisplayJson.Options)
    {
        // Un dato que falta debe dar error al leer, no convertirse en un cero o un null.
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    public static string DefaultPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NTScreenManager", "profiles.json");

    public ProfileCollection Load() => WithLock(ReadFile);

    /// <summary>Lee, modifica y guarda en un solo paso, sin perder cambios hechos desde otra instancia.</summary>
    /// <remarks>Si <paramref name="change"/> falla, no se guarda nada.</remarks>
    public ProfileCollection Update(Action<ProfileCollection> change) => WithLock(() =>
    {
        var profiles = ReadFile();
        change(profiles);
        WriteFile(profiles);
        return profiles;
    });

    private ProfileCollection ReadFile()
    {
        byte[] json;
        try
        {
            json = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new ProfileCollection();
        }

        try
        {
            return Parse(json);
        }
        catch (Exception ex) when (ex is JsonException or InvalidProfileFileException)
        {
            var backup = FreeBackupPath();
            File.Move(path, backup);
            onCorruptFile(backup);
            return new ProfileCollection();
        }
    }

    private static ProfileCollection Parse(byte[] json)
    {
        // La versión se mira antes que el resto: un formato futuro no es un archivo corrupto.
        var version = JsonSerializer.Deserialize<VersionOnly>(json, Options)?.Version;
        if (version > CurrentVersion)
        {
            throw new ProfileException(
                "Los perfiles se guardaron con una versión más reciente de NTScreenManager. Actualiza la aplicación para usarlos.");
        }

        if (version != CurrentVersion)
        {
            throw new InvalidProfileFileException();
        }

        var file = JsonSerializer.Deserialize<ProfileFile>(json, Options)!;
        if (file.Profiles.Any(profile => profile is null || profile.Monitors.Any(monitor => monitor is null)))
        {
            throw new InvalidProfileFileException();
        }

        try
        {
            return new ProfileCollection(file.Profiles);
        }
        catch (ProfileException)
        {
            throw new InvalidProfileFileException();
        }
    }

    private void WriteFile(ProfileCollection profiles)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // El temporal va en la misma carpeta para que el reemplazo sea atómico.
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, new ProfileFile(CurrentVersion, profiles.Items), Options);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    /// <summary>No pisa copias anteriores.</summary>
    private string FreeBackupPath()
    {
        var backup = $"{path}.bak";
        for (var number = 2; File.Exists(backup); number++)
        {
            backup = $"{path}.{number}.bak";
        }

        return backup;
    }

    /// <summary>La App y la CLI pueden usar el archivo a la vez.</summary>
    private static T WithLock<T>(Func<T> action)
    {
        using var mutex = new Mutex(false, @"Local\NTScreenManager.Profiles");
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(10)))
            {
                throw new ProfileException("Otra ventana de NTScreenManager está usando los perfiles. Inténtalo de nuevo.");
            }
        }
        catch (AbandonedMutexException)
        {
            // El otro proceso se cerró sin liberarlo. El archivo sigue íntegro porque se reemplaza de forma atómica.
        }

        try
        {
            return action();
        }
        finally
        {
            mutex.ReleaseMutex();
        }
    }

    private sealed record VersionOnly(int Version);

    private sealed record ProfileFile(int Version, IReadOnlyList<DisplayProfile> Profiles);

    private sealed class InvalidProfileFileException : Exception;
}
