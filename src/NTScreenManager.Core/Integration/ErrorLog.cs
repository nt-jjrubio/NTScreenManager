using System.Text;

namespace NTScreenManager.Core.Integration;

/// <summary>
/// Registro de errores en un archivo de texto. Al llegar al límite, el archivo pasa a ser el anterior y se empieza otro,
/// así que nunca hay más de dos.
/// </summary>
public sealed class ErrorLog(string directory, long maxFileBytes = 512 * 1024)
{
    // Un solo mensaje enorme no debe saltarse el límite.
    private const int MaxEntryChars = 16 * 1024;

    private readonly Lock _lock = new();

    public static string DefaultDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NTScreenManager", "logs");

    public string CurrentPath { get; } = Path.Combine(directory, "errors.log");

    public string PreviousPath { get; } = Path.Combine(directory, "errors.old.log");

    public void Write(Exception exception) => Write(exception.ToString());

    /// <summary>Añade una entrada. Si no se puede escribir, no hace nada: el registro no debe causar otro error.</summary>
    public void Write(string message)
    {
        var text = message.Length <= MaxEntryChars ? message : message[..MaxEntryChars];
        var entry = Encoding.UTF8.GetBytes($"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} {text}{Environment.NewLine}");

        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(directory);
                var current = new FileInfo(CurrentPath);
                if (current.Exists && current.Length + entry.Length > maxFileBytes)
                {
                    File.Move(CurrentPath, PreviousPath, overwrite: true);
                }

                using var stream = new FileStream(CurrentPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                stream.Write(entry);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}
