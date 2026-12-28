namespace NTScreenManager.Core.Displays;

public interface IDisplayApi
{
    /// <summary>Sesión de escritorio remoto: Windows no deja cambiar los monitores físicos.</summary>
    bool IsRemoteSession { get; }

    /// <summary>Lee todas las rutas posibles, incluidas las de monitores apagados.</summary>
    DisplaySnapshot Query();

    /// <summary>Comprueba si Windows aceptaría la configuración, sin cambiar nada.</summary>
    /// <param name="allowChanges">Permite que Windows ajuste lo que no pueda aplicar tal cual.</param>
    /// <exception cref="DisplayApiException">Windows la rechaza.</exception>
    void Validate(DisplayConfiguration configuration, bool allowChanges);

    /// <summary>Cambia las pantallas de verdad. No lo guarda en la base de datos de Windows.</summary>
    /// <param name="allowChanges">Permite que Windows ajuste lo que no pueda aplicar tal cual.</param>
    /// <exception cref="DisplayApiException">Windows la rechaza.</exception>
    void Apply(DisplayConfiguration configuration, bool allowChanges);

    /// <summary>
    /// Guarda en la base de datos de Windows la configuración que ya está activa, para que la mantenga al reiniciar.
    /// </summary>
    /// <exception cref="DisplayApiException">Windows la rechaza.</exception>
    void SaveToWindows(DisplayConfiguration active);

    /// <summary>Comprueba si Windows puede extender el escritorio a todos los monitores, sin cambiar nada.</summary>
    /// <exception cref="DisplayApiException">Windows no puede.</exception>
    void ValidateExtend();

    /// <summary>Extiende el escritorio con la disposición que elija Windows.</summary>
    /// <remarks>Windows puede dejar algún monitor apagado sin dar error.</remarks>
    /// <exception cref="DisplayApiException">Windows no puede.</exception>
    void ApplyExtend();

    /// <summary>Vuelve a la última configuración que Windows tiene guardada para los monitores conectados.</summary>
    /// <exception cref="DisplayApiException">Windows la rechaza.</exception>
    void ApplySavedByWindows();
}
