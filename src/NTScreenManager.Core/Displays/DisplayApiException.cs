using System.ComponentModel;
using Windows.Win32.Foundation;

namespace NTScreenManager.Core.Displays;

/// <summary>Error de la API de pantallas. El mensaje está pensado para mostrarse al usuario.</summary>
public sealed class DisplayApiException(string function, int errorCode)
    : Exception($"{Explain(errorCode)} ({function}, error {errorCode})")
{
    public int ErrorCode { get; } = errorCode;

    private static string Explain(int errorCode) => (WIN32_ERROR)errorCode switch
    {
        WIN32_ERROR.ERROR_ACCESS_DENIED =>
            "Windows no permite acceder a las pantallas desde esta sesión. Ocurre, por ejemplo, en escritorio remoto.",
        WIN32_ERROR.ERROR_GEN_FAILURE or WIN32_ERROR.ERROR_INVALID_PARAMETER or WIN32_ERROR.ERROR_BAD_CONFIGURATION =>
            "La gráfica no admite esta combinación de monitores, resoluciones y frecuencias.",
        WIN32_ERROR.ERROR_NOT_SUPPORTED =>
            "El controlador de la gráfica no permite gestionar las pantallas.",
        _ => $"Windows ha dado un error: {new Win32Exception(errorCode).Message}",
    };
}
