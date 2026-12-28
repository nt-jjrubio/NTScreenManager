using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>Cambio ya validado por Windows y listo para aplicar.</summary>
/// <param name="Previous">Configuración activa antes del cambio, para poder revertir.</param>
/// <param name="AllowChanges">Windows no acepta el perfil tal cual y ajustará algo.</param>
/// <param name="AlreadyActive">La configuración activa ya es la del perfil.</param>
public sealed record PreparedChange(
    IReadOnlyList<ProfileMonitor> Monitors,
    DisplayConfiguration Configuration,
    DisplayConfiguration Previous,
    bool AllowChanges,
    bool AlreadyActive);

public sealed class ProfileApplier(IDisplayApi api)
{
    /// <summary>Resuelve el perfil con los monitores conectados y lo valida. No cambia nada.</summary>
    /// <exception cref="ProfileException">El perfil no se puede aplicar.</exception>
    /// <exception cref="DisplayApiException">Windows lo rechaza.</exception>
    public PreparedChange Prepare(IReadOnlyList<ProfileMonitor> monitors)
    {
        if (api.IsRemoteSession)
        {
            throw new ProfileException("No se pueden cambiar las pantallas desde una sesión de escritorio remoto.");
        }

        var snapshot = api.Query();
        var configuration = ConfigurationBuilder.Build(monitors, snapshot);
        var allowChanges = ValidateAllowingChanges(configuration);

        return new PreparedChange(
            monitors,
            configuration,
            DisplayConfiguration.FromActivePaths(snapshot),
            allowChanges,
            IsActive(monitors, snapshot));
    }

    /// <summary>Aplica el cambio y lo revierte si no se confirma o si algo falla.</summary>
    /// <param name="confirm">
    /// Pregunta al usuario. Recibe las diferencias entre el perfil y lo que Windows ha aplicado.
    /// </param>
    /// <returns><c>true</c> si se confirma, <c>false</c> si se revierte.</returns>
    public bool Apply(PreparedChange change, Func<IReadOnlyList<string>, bool> confirm)
    {
        var confirmed = false;
        try
        {
            api.Apply(change.Configuration, change.AllowChanges);
            var actual = ProfileCapture.FromSnapshot(api.Query());
            confirmed = confirm(ProfileComparer.FindDifferences(change.Monitors, actual));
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

    private static bool IsActive(IReadOnlyList<ProfileMonitor> monitors, DisplaySnapshot snapshot)
    {
        try
        {
            return ProfileComparer.FindDifferences(monitors, ProfileCapture.FromSnapshot(snapshot)).Count == 0;
        }
        catch (ProfileException)
        {
            // La configuración actual no se puede expresar como perfil, por ejemplo si hay pantallas duplicadas.
            return false;
        }
    }
}
