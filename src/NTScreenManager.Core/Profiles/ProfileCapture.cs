using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

public static class ProfileCapture
{
    /// <summary>Convierte la configuración activa en los monitores de un perfil.</summary>
    /// <exception cref="ProfileException">La configuración actual no se puede guardar.</exception>
    public static IReadOnlyList<ProfileMonitor> FromSnapshot(DisplaySnapshot snapshot)
    {
        var active = snapshot.Paths.Where(path => path.IsActive).ToList();
        if (active.Count == 0)
        {
            throw new ProfileException("No hay ningún monitor activo que guardar.");
        }

        // En modo espejo, varios monitores muestran el mismo source.
        var mirrored = active
            .GroupBy(path => (path.Source.AdapterId, path.Source.Id))
            .FirstOrDefault(group => group.Count() > 1);
        if (mirrored is not null)
        {
            var names = string.Join(" y ", mirrored.Select(path => FindName(snapshot, path).Name));
            throw new ProfileException(
                $"No se puede guardar un perfil con pantallas duplicadas ({names}). " +
                "Cambia a pantallas extendidas y vuelve a intentarlo.");
        }

        return active.Select(path => Capture(snapshot, path)).ToList();
    }

    /// <summary>Como <see cref="FromSnapshot"/>, pero devuelve <c>null</c> si no se puede guardar.</summary>
    public static IReadOnlyList<ProfileMonitor>? TryFromSnapshot(DisplaySnapshot snapshot)
    {
        try
        {
            return FromSnapshot(snapshot);
        }
        catch (ProfileException)
        {
            return null;
        }
    }

    private static ProfileMonitor Capture(DisplaySnapshot snapshot, DisplayPath path)
    {
        var monitor = FindName(snapshot, path);
        var source = FindMode(snapshot, path.Source.ModeIndex)?.Source;
        var target = FindMode(snapshot, path.Target.ModeIndex)?.Target;

        if (monitor.DevicePath.Length == 0 || source is null || target is null)
        {
            throw new ProfileException($"Windows no da todos los datos de «{monitor.Name}», así que no se puede guardar.");
        }

        return new ProfileMonitor(
            monitor.DevicePath,
            monitor.Name,
            source.Position,
            source.Resolution,
            target.VSyncFreq,
            path.Target.Rotation,
            source.PixelFormat,
            path.Target.Scaling,
            target);
    }

    private static (string Name, string DevicePath) FindName(DisplaySnapshot snapshot, DisplayPath path)
    {
        var target = snapshot.TargetNames.FirstOrDefault(
            name => name.AdapterId == path.Target.AdapterId && name.Id == path.Target.Id);
        return (MonitorInfo.DisplayName(target, path.Target.OutputTechnology), target?.DevicePath ?? "");
    }

    private static DisplayMode? FindMode(DisplaySnapshot snapshot, uint index) =>
        index < snapshot.Modes.Count ? snapshot.Modes[(int)index] : null;
}
