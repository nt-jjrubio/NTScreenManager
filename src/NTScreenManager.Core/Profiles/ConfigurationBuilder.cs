using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>Convierte un perfil en una configuración con los identificadores que Windows usa ahora mismo.</summary>
public static class ConfigurationBuilder
{
    /// <remarks>Solo incluye las rutas del perfil: Windows apaga los monitores que no aparecen.</remarks>
    /// <exception cref="ProfileException">El perfil no se puede aplicar con los monitores conectados.</exception>
    public static DisplayConfiguration Build(IReadOnlyList<ProfileMonitor> monitors, DisplaySnapshot snapshot)
    {
        if (monitors.Count == 0)
        {
            throw new ProfileException("El perfil no tiene ningún monitor.");
        }

        if (monitors.DistinctBy(monitor => monitor.DevicePath, StringComparer.OrdinalIgnoreCase).Count() < monitors.Count)
        {
            throw new ProfileException("El perfil incluye dos veces el mismo monitor.");
        }

        var missing = FindMissing(monitors, snapshot);
        if (missing.Count > 0)
        {
            throw new ProfileException(
                $"No se ha cambiado nada porque falta por conectar: {string.Join(", ", missing.Select(m => m.FriendlyName))}.");
        }

        var candidates = monitors.Select(monitor => FindPaths(monitor.DevicePath, snapshot)).ToList();
        var assigned = AssignSources(candidates);

        var paths = new List<DisplayPath>();
        var modes = new List<DisplayMode>();
        foreach (var (monitor, path) in monitors.Zip(assigned))
        {
            var (source, target) = (path.Source, path.Target);

            paths.Add(new DisplayPath(
                source with { ModeIndex = (uint)modes.Count, StatusFlags = 0 },
                target with
                {
                    ModeIndex = (uint)modes.Count + 1,
                    Rotation = monitor.Rotation,
                    Scaling = monitor.Scaling,
                    RefreshRate = monitor.Refresh,
                    ScanLineOrdering = monitor.TargetMode.ScanLineOrdering,
                    StatusFlags = 0,
                },
                DisplayPath.ActiveFlag));

            modes.Add(new DisplayMode(
                source.AdapterId, source.Id, new SourceMode(monitor.Resolution, monitor.PixelFormat, monitor.Position), null));
            modes.Add(new DisplayMode(target.AdapterId, target.Id, null, monitor.TargetMode));
        }

        return new DisplayConfiguration(paths, modes);
    }

    /// <summary>Monitores del perfil que no están conectados.</summary>
    public static IReadOnlyList<ProfileMonitor> FindMissing(
        IReadOnlyList<ProfileMonitor> monitors, DisplaySnapshot snapshot) =>
        monitors.Where(monitor => FindPaths(monitor.DevicePath, snapshot).Count == 0).ToList();

    /// <summary>Enciende un solo monitor y deja que Windows elija el modo. Requiere permitir cambios.</summary>
    /// <exception cref="ProfileException">El monitor no está conectado.</exception>
    public static DisplayConfiguration BuildSingleWithoutMode(string devicePath, DisplaySnapshot snapshot)
    {
        var path = FindPaths(devicePath, snapshot).FirstOrDefault()
            ?? throw new ProfileException("El monitor no está conectado.");

        return new DisplayConfiguration(
            [
                new DisplayPath(
                    path.Source with { ModeIndex = DisplayPath.NoMode, StatusFlags = 0 },
                    path.Target with
                    {
                        ModeIndex = DisplayPath.NoMode,
                        Rotation = DisplayRotation.None,
                        Scaling = DisplayScaling.Preferred,
                        RefreshRate = new Rational(0, 0),
                        ScanLineOrdering = ScanLineOrdering.Unspecified,
                        StatusFlags = 0,
                    },
                    DisplayPath.ActiveFlag),
            ],
            []);
    }

    /// <summary>Comprueba que la gráfica tiene un source para cada monitor.</summary>
    /// <exception cref="ProfileException">No puede usarlos todos a la vez.</exception>
    public static void EnsureCanActivate(IEnumerable<string> devicePaths, DisplaySnapshot snapshot) =>
        AssignSources(devicePaths.Select(devicePath => FindPaths(devicePath, snapshot)).ToList());

    /// <summary>Rutas posibles de un monitor, una por source. La activa va primero, para cambiar lo mínimo.</summary>
    private static List<DisplayPath> FindPaths(string devicePath, DisplaySnapshot snapshot)
    {
        var targets = snapshot.TargetNames
            .Where(name => name.DevicePath.Equals(devicePath, StringComparison.OrdinalIgnoreCase))
            .Select(name => (name.AdapterId, name.Id))
            .ToHashSet();

        return snapshot.Paths
            .Where(path => path.Target.Available && targets.Contains((path.Target.AdapterId, path.Target.Id)))
            .OrderByDescending(path => path.IsActive)
            .ToList();
    }

    /// <summary>
    /// Da a cada monitor un source distinto dentro de su adaptador. No basta con coger el primero libre: cada
    /// monitor puede admitir solo algunos, así que si hace falta se recolocan los ya asignados.
    /// </summary>
    private static DisplayPath[] AssignSources(List<List<DisplayPath>> candidates)
    {
        var owners = new Dictionary<(AdapterId, uint), int>();
        var assigned = new DisplayPath[candidates.Count];

        bool TryAssign(int monitor, HashSet<(AdapterId, uint)> visited)
        {
            foreach (var path in candidates[monitor])
            {
                var source = (path.Source.AdapterId, path.Source.Id);
                if (!visited.Add(source))
                {
                    continue;
                }

                if (!owners.TryGetValue(source, out var owner) || TryAssign(owner, visited))
                {
                    owners[source] = monitor;
                    assigned[monitor] = path;
                    return true;
                }
            }

            return false;
        }

        // Primero los que ya están activos, para que conserven su source.
        foreach (var monitor in Enumerable.Range(0, candidates.Count).OrderByDescending(i => candidates[i][0].IsActive))
        {
            if (!TryAssign(monitor, []))
            {
                throw new ProfileException("La gráfica no puede usar a la vez todos esos monitores.");
            }
        }

        return assigned;
    }
}
