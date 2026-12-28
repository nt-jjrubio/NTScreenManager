namespace NTScreenManager.Core.Displays;

public interface IDisplayApi
{
    /// <summary>Lee todas las rutas posibles, incluidas las de monitores apagados.</summary>
    DisplaySnapshot Query();

    /// <summary>Comprueba si Windows aceptaría la configuración, sin cambiar nada.</summary>
    /// <exception cref="DisplayApiException">Windows la rechaza.</exception>
    void Validate(DisplayConfiguration configuration);

    /// <summary>Cambia las pantallas de verdad. No lo guarda en la base de datos de Windows.</summary>
    /// <exception cref="DisplayApiException">Windows la rechaza.</exception>
    void Apply(DisplayConfiguration configuration);
}
