using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>Cambio ya validado por Windows y listo para aplicar.</summary>
/// <param name="Expected">Resultado esperado, o <c>null</c> si la disposición la elige Windows.</param>
/// <param name="Configuration">Lo que se aplica, o <c>null</c> para que Windows extienda el escritorio.</param>
/// <param name="Previous">Configuración activa antes del cambio, para poder revertir.</param>
/// <param name="AllowChanges">Windows no acepta la configuración tal cual y ajustará algo.</param>
/// <param name="AlreadyActive">La configuración activa ya es la pedida.</param>
/// <param name="RequiredMonitors">Rutas de los monitores que deben quedar activos. Si falta alguno, se revierte.</param>
public sealed record PreparedChange(
    IReadOnlyList<ProfileMonitor>? Expected,
    DisplayConfiguration? Configuration,
    DisplayConfiguration Previous,
    bool AllowChanges,
    bool AlreadyActive,
    IReadOnlyList<string> RequiredMonitors);

/// <summary>Prepara y aplica cambios de pantalla: perfiles, «Extender» y «Solo un monitor».</summary>
public sealed class ProfileApplier(IDisplayApi api)
{
    /// <summary>Resuelve el perfil con los monitores conectados y lo valida. No cambia nada.</summary>
    /// <exception cref="ProfileException">El perfil no se puede aplicar.</exception>
    /// <exception cref="DisplayApiException">Windows lo rechaza.</exception>
    public PreparedChange Prepare(IReadOnlyList<ProfileMonitor> monitors) => Prepare(monitors, QueryLocal(), []);

    /// <summary>
    /// Prepara el encendido de todos los monitores conectados con su última disposición conocida o, si no hay
    /// ninguna, con la que elija Windows. No cambia nada.
    /// </summary>
    /// <exception cref="ProfileException">La gráfica no puede usarlos todos a la vez.</exception>
    /// <exception cref="DisplayApiException">Windows lo rechaza.</exception>
    public PreparedChange PrepareExtend(LayoutCollection layouts)
    {
        var snapshot = QueryLocal();
        var monitors = MonitorInfo.FromSnapshot(snapshot);
        var devicePaths = monitors.Select(monitor => monitor.DevicePath).ToList();

        // Con todos activos no hay nada que extender. En modo espejo sí: están activos, pero duplicados.
        if (monitors.All(monitor => monitor.IsActive) && ProfileCapture.TryFromSnapshot(snapshot) is { } current)
        {
            return Prepare(current, snapshot, devicePaths);
        }

        if (layouts.Find(devicePaths) is { } layout)
        {
            return Prepare(layout, snapshot, devicePaths);
        }

        ConfigurationBuilder.EnsureCanActivate(devicePaths, snapshot);
        api.ValidateExtend();
        return new PreparedChange(
            Expected: null,
            Configuration: null,
            DisplayConfiguration.FromActivePaths(snapshot),
            AllowChanges: false,
            AlreadyActive: false,
            devicePaths);
    }

    /// <summary>Prepara el uso de un solo monitor, con su último modo conocido. No cambia nada.</summary>
    /// <exception cref="ProfileException">El monitor no está conectado.</exception>
    /// <exception cref="DisplayApiException">Windows lo rechaza.</exception>
    public PreparedChange PrepareSingle(string devicePath, LayoutCollection layouts, ProfileCollection profiles)
    {
        var snapshot = QueryLocal();
        if (SingleMonitor.Resolve(devicePath, snapshot, layouts, profiles) is { } monitor)
        {
            return Prepare([monitor], snapshot, [devicePath]);
        }

        var configuration = ConfigurationBuilder.BuildSingleWithoutMode(devicePath, snapshot);
        api.Validate(configuration, allowChanges: true);
        return new PreparedChange(
            Expected: null,
            configuration,
            DisplayConfiguration.FromActivePaths(snapshot),
            AllowChanges: true,
            AlreadyActive: false,
            [devicePath]);
    }

    /// <summary>Aplica el cambio y lo revierte si no se confirma o si algo falla.</summary>
    /// <param name="confirm">
    /// Pregunta al usuario. Recibe las diferencias entre lo pedido y lo que Windows ha aplicado.
    /// </param>
    /// <returns><c>true</c> si se confirma, <c>false</c> si se revierte.</returns>
    /// <exception cref="ProfileException">Algún monitor imprescindible ha quedado apagado. Ya se ha revertido.</exception>
    public bool Apply(PreparedChange change, Func<IReadOnlyList<string>, bool> confirm)
    {
        var confirmed = false;
        try
        {
            if (change.Configuration is { } configuration)
            {
                api.Apply(configuration, change.AllowChanges);
            }
            else
            {
                api.ApplyExtend();
            }

            var actual = ProfileCapture.FromSnapshot(api.Query());
            if (change.RequiredMonitors.Except(actual.Select(m => m.DevicePath), StringComparer.OrdinalIgnoreCase).Any())
            {
                throw new ProfileException(
                    "La gráfica no admite esa combinación de pantallas. Se ha vuelto a la configuración anterior.");
            }

            confirmed = confirm(change.Expected is null ? [] : ProfileComparer.FindDifferences(change.Expected, actual));
        }
        finally
        {
            if (!confirmed)
            {
                Restore(change.Previous);
            }
        }

        return confirmed;
    }

    /// <summary>Hace que Windows mantenga la configuración activa al reiniciar.</summary>
    /// <exception cref="DisplayApiException">Windows no la guarda. La configuración sigue activa.</exception>
    public void SaveCurrentToWindows() => api.SaveToWindows(DisplayConfiguration.FromActivePaths(api.Query()));

    private PreparedChange Prepare(
        IReadOnlyList<ProfileMonitor> monitors, DisplaySnapshot snapshot, IReadOnlyList<string> requiredMonitors)
    {
        var configuration = ConfigurationBuilder.Build(monitors, snapshot);
        var allowChanges = ValidateAllowingChanges(configuration);
        var alreadyActive = ProfileCapture.TryFromSnapshot(snapshot) is { } current
            && ProfileComparer.FindDifferences(monitors, current).Count == 0;

        return new PreparedChange(
            monitors,
            configuration,
            DisplayConfiguration.FromActivePaths(snapshot),
            allowChanges,
            alreadyActive,
            requiredMonitors);
    }

    private DisplaySnapshot QueryLocal() => api.IsRemoteSession
        ? throw new ProfileException("No se pueden cambiar las pantallas desde una sesión de escritorio remoto.")
        : api.Query();

    private void Restore(DisplayConfiguration previous)
    {
        try
        {
            api.Apply(previous, ValidateAllowingChanges(previous));
        }
        catch (DisplayApiException)
        {
            // Puede haberse desconectado un monitor mientras tanto. Lo primero es que el usuario tenga imagen.
            api.ApplySavedByWindows();
        }
    }

    /// <returns>Si hace falta permitir que Windows ajuste la configuración.</returns>
    private bool ValidateAllowingChanges(DisplayConfiguration configuration)
    {
        try
        {
            api.Validate(configuration, allowChanges: false);
            return false;
        }
        catch (DisplayApiException)
        {
            api.Validate(configuration, allowChanges: true);
            return true;
        }
    }
}
