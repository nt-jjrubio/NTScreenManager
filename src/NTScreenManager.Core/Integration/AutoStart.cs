using System.Security;
using Microsoft.Win32;

namespace NTScreenManager.Core.Integration;

/// <summary>Inicio de la aplicación con la sesión del usuario, sin permisos de administrador.</summary>
/// <param name="executablePath">Ejecutable que debe arrancar Windows.</param>
/// <param name="baseKey">Clave de HKCU que contiene <c>Run</c>. Solo se cambia en los tests.</param>
public sealed class AutoStart(string executablePath, string baseKey = @"Software\Microsoft\Windows\CurrentVersion")
{
    private const string ValueName = "NTScreenManager";

    private readonly string _runKey = $@"{baseKey}\Run";

    // Aquí anota Windows las aplicaciones que el usuario desactiva desde el Administrador de tareas o Configuración.
    private readonly string _approvedKey = $@"{baseKey}\Explorer\StartupApproved\Run";

    // Con comillas, porque la ruta puede tener espacios.
    private readonly string _command = $"\"{executablePath}\"";

    /// <summary>Indica si Windows va a arrancar este ejecutable, no otra copia que esté en otra carpeta.</summary>
    public bool IsEnabled() => Guard(() =>
    {
        using var run = Registry.CurrentUser.OpenSubKey(_runKey);
        using var approved = Registry.CurrentUser.OpenSubKey(_approvedKey);

        // El primer byte es impar cuando está desactivada.
        var blocked = approved?.GetValue(ValueName) is byte[] { Length: > 0 } state && state[0] % 2 == 1;
        return !blocked && string.Equals(run?.GetValue(ValueName) as string, _command, StringComparison.OrdinalIgnoreCase);
    });

    public void SetEnabled(bool enabled) => Guard(() =>
    {
        using (var approved = Registry.CurrentUser.OpenSubKey(_approvedKey, writable: true))
        {
            approved?.DeleteValue(ValueName, throwOnMissingValue: false);
        }

        using var run = Registry.CurrentUser.CreateSubKey(_runKey);
        if (enabled)
        {
            run.SetValue(ValueName, _command);
        }
        else
        {
            run.DeleteValue(ValueName, throwOnMissingValue: false);
        }

        return enabled;
    });

    private static bool Guard(Func<bool> action)
    {
        try
        {
            return action();
        }
        catch (SecurityException ex)
        {
            throw new UnauthorizedAccessException("Windows no permite cambiar el inicio automático.", ex);
        }
    }
}
