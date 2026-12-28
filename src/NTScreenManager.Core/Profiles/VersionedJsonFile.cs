using System.Text.Json;
using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>El contenido no cumple el formato, así que el archivo se trata como dañado.</summary>
internal sealed class InvalidFileContentException : Exception;

/// <summary>
/// Archivo JSON con campo <c>version</c>, escritura atómica, copia de los archivos dañados y bloqueo entre procesos.
/// </summary>
/// <param name="lockName">Nombre del bloqueo, común a todos los procesos que usan el archivo.</param>
/// <param name="parse">Convierte el JSON. Si el contenido no es válido, lanza <see cref="InvalidFileContentException"/>.</param>
/// <param name="toFile">Objeto que se escribe, incluido el campo <c>version</c>.</param>
/// <param name="onCorruptFile">Recibe la ruta de la copia donde se conserva un archivo dañado.</param>
internal sealed class VersionedJsonFile<T>(
    string path,
    string lockName,
    Func<byte[], T> parse,
    Func<T, object> toFile,
    Func<T> empty,
    Action<string> onCorruptFile)
{
    public const int CurrentVersion = 1;

    public static JsonSerializerOptions Options { get; } = new(DisplayJson.Options)
    {
        // Un dato que falta debe dar error al leer, no convertirse en un cero o un null.
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    public T Load() => WithLock(ReadFile);

    /// <summary>Lee, modifica y guarda en un solo paso, sin perder cambios hechos desde otra instancia.</summary>
    /// <param name="change">Devuelve <c>false</c> si no hay nada que guardar. Si falla, tampoco se guarda.</param>
    public T Update(Func<T, bool> change) => WithLock(() =>
    {
        var content = ReadFile();
        if (change(content))
        {
            WriteFile(content);
        }

        return content;
    });

    private T ReadFile()
    {
        byte[] json;
        try
        {
            json = File.ReadAllBytes(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return empty();
        }

        try
        {
            CheckVersion(json);
            return parse(json);
        }
        catch (Exception ex) when (ex is JsonException or InvalidFileContentException)
        {
            var backup = FreeBackupPath();
            File.Move(path, backup);
            onCorruptFile(backup);
            return empty();
        }
    }

    /// <summary>La versión se mira antes que el resto: un formato futuro no es un archivo dañado.</summary>
    private void CheckVersion(byte[] json)
    {
        var version = JsonSerializer.Deserialize<VersionOnly>(json, Options)?.Version;
        if (version > CurrentVersion)
        {
            throw new ProfileException(
                $"El archivo {Path.GetFileName(path)} se guardó con una versión más reciente de NTScreenManager. " +
                "Actualiza la aplicación para usarlo.");
        }

        if (version != CurrentVersion)
        {
            throw new InvalidFileContentException();
        }
    }

    private void WriteFile(T content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // El temporal va en la misma carpeta para que el reemplazo sea atómico.
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, toFile(content), Options);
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
    private T WithLock(Func<T> action)
    {
        using var mutex = new Mutex(false, $@"Local\{lockName}");
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(10)))
            {
                throw new ProfileException("Otra ventana de NTScreenManager está usando los datos. Inténtalo de nuevo.");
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
}
