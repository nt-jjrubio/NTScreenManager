using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>Opción que elige el usuario.</summary>
public abstract record DisplayTarget
{
    private DisplayTarget()
    {
    }

    public sealed record Profile(Guid Id) : DisplayTarget;

    public sealed record Extend : DisplayTarget;

    public sealed record Single(string DevicePath) : DisplayTarget;
}

/// <summary>Pregunta que hay que hacer al usuario con el cambio ya aplicado.</summary>
/// <param name="Differences">Diferencias entre lo pedido y lo que Windows ha aplicado.</param>
/// <param name="ChosenByWindows">No se conocía ninguna disposición y la ha elegido Windows.</param>
public sealed record ConfirmationRequest(IReadOnlyList<string> Differences, bool ChosenByWindows);

public enum SwitchResult
{
    Applied,
    AlreadyActive,
    Reverted,
}

/// <summary>
/// Cambio de pantallas completo, común a la App y la CLI: recuerda la disposición, aplica, pide confirmación si hace
/// falta, revierte o guarda. Las llamadas bloquean: no usarlas desde el hilo de la interfaz.
/// </summary>
/// <param name="warn">Avisos que no impiden el cambio, en texto para el usuario.</param>
/// <param name="lockName">Bloqueo entre procesos. Solo se cambia en los tests.</param>
public sealed class DisplaySwitcher(
    IDisplayApi api,
    ProfileStore profiles,
    LayoutStore layouts,
    Action<string> warn,
    string lockName = "NTScreenManager.Switch")
{
    private readonly ProfileApplier _applier = new(api);

    /// <summary>Lee la configuración actual para guardarla en un perfil.</summary>
    /// <exception cref="ProfileException">No se puede guardar.</exception>
    public IReadOnlyList<ProfileMonitor> CaptureCurrent() => api.IsRemoteSession
        ? throw new ProfileException("No se puede guardar un perfil desde una sesión de escritorio remoto.")
        : ProfileCapture.FromSnapshot(api.Query());

    /// <summary>Recuerda la disposición actual y devuelve las opciones disponibles.</summary>
    public MenuState ReadMenu()
    {
        RememberLayout();
        return MenuState.Create(api.Query(), layouts.Load(), profiles.Load());
    }

    /// <summary>
    /// Recuerda la disposición si todos los monitores están activos. No hace nada durante un cambio, porque podría
    /// revertirse. Un fallo solo se avisa.
    /// </summary>
    public void RememberLayout()
    {
        using var switching = TryLock();
        if (switching is not null)
        {
            WarnOnFailure("No se ha podido guardar la disposición actual.", () => layouts.RememberCurrent(api));
        }
    }

    /// <summary>Comprueba si se puede aplicar, sin cambiar ni guardar nada.</summary>
    public PreparedChange Prepare(DisplayTarget target) => Prepare(target, out _);

    /// <summary>Aplica una opción.</summary>
    /// <param name="alwaysConfirm">Pedir confirmación aunque el perfil ya se confirmara antes.</param>
    /// <param name="confirm">
    /// Pregunta al usuario. Solo se llama si hace falta. Si devuelve <c>false</c> o falla, se revierte.
    /// </param>
    /// <exception cref="ProfileException">No se puede aplicar, o ya hay otro cambio en curso.</exception>
    /// <exception cref="DisplayApiException">Windows lo rechaza.</exception>
    public SwitchResult Switch(DisplayTarget target, bool alwaysConfirm, Func<ConfirmationRequest, bool> confirm)
    {
        using var switching = TryLock() ?? throw new ProfileException("Ya hay un cambio de pantallas en curso.");

        // Antes de cambiar nada, para que «Extender» pueda volver a la disposición actual.
        RememberLayout();

        var change = Prepare(target, out var profile);
        if (change.AlreadyActive)
        {
            return SwitchResult.AlreadyActive;
        }

        var confirmed = _applier.Apply(change, differences =>
        {
            // Sin preguntar solo si el resultado es exactamente una configuración que ya se ha usado.
            var mustAsk = alwaysConfirm
                || profile is { Confirmed: false }
                || change.Expected is null
                || differences.Count > 0;
            return !mustAsk || confirm(new ConfirmationRequest(differences, change.Expected is null));
        });

        if (!confirmed)
        {
            return SwitchResult.Reverted;
        }

        if (profile is { Confirmed: false })
        {
            WarnOnFailure(
                "No se ha podido anotar que el perfil está confirmado.",
                () => profiles.Update(items => items.Confirm(profile.Id, profile.Monitors)));
        }

        WarnOnFailure("Windows no ha guardado el cambio y puede perderse al reiniciar.", _applier.SaveCurrentToWindows);
        RememberLayout();
        return SwitchResult.Applied;
    }

    private PreparedChange Prepare(DisplayTarget target, out DisplayProfile? profile)
    {
        profile = null;
        switch (target)
        {
            case DisplayTarget.Profile(var id):
                profile = profiles.Load().Items.FirstOrDefault(item => item.Id == id)
                    ?? throw new ProfileException("El perfil ya no existe.");
                return _applier.Prepare(profile.Monitors);

            case DisplayTarget.Single(var devicePath):
                return _applier.PrepareSingle(devicePath, layouts.Load(), profiles.Load());

            default:
                return _applier.PrepareExtend(layouts.Load());
        }
    }

    private void WarnOnFailure(string message, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is DisplayApiException or ProfileException or IOException or UnauthorizedAccessException)
        {
            warn($"{message} {ex.Message}");
        }
    }

    /// <summary>Bloqueo de los cambios, también entre la App y la CLI.</summary>
    /// <returns><c>null</c> si hay un cambio en curso en otro hilo o proceso.</returns>
    private SwitchLock? TryLock()
    {
        var mutex = new Mutex(false, $@"Local\{lockName}");
        try
        {
            if (!mutex.WaitOne(0))
            {
                mutex.Dispose();
                return null;
            }
        }
        catch (AbandonedMutexException)
        {
            // El otro proceso se cerró a mitad de un cambio. El bloqueo ya es nuestro.
        }

        return new SwitchLock(mutex);
    }

    private sealed class SwitchLock(Mutex mutex) : IDisposable
    {
        public void Dispose()
        {
            mutex.ReleaseMutex();
            mutex.Dispose();
        }
    }
}
