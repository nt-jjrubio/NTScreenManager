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

    /// <summary>Vuelve a la última configuración que Windows tiene guardada para los monitores conectados.</summary>
    /// <exception cref="DisplayApiException">Windows la rechaza.</exception>
    void ApplySavedByWindows();
}
