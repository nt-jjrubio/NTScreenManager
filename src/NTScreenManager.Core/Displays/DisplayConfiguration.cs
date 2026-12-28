namespace NTScreenManager.Core.Displays;

/// <summary>Rutas activas y sus modos: lo que se entrega a SetDisplayConfig.</summary>
public sealed record DisplayConfiguration(IReadOnlyList<DisplayPath> Paths, IReadOnlyList<DisplayMode> Modes)
{
    /// <summary>
    /// Extrae las rutas activas de un volcado, solo con los modos que usan y los índices recalculados.
    /// </summary>
    public static DisplayConfiguration FromActivePaths(DisplaySnapshot snapshot)
    {
        var modes = new List<DisplayMode>();
        var newIndexes = new Dictionary<uint, uint>();

        uint Remap(uint index)
        {
            if (index == DisplayPath.NoMode)
            {
                return index;
            }

            if (!newIndexes.TryGetValue(index, out var newIndex))
            {
                newIndex = (uint)modes.Count;
                modes.Add(snapshot.Modes[(int)index]);
                newIndexes.Add(index, newIndex);
            }

            return newIndex;
        }

        var paths = snapshot.Paths
            .Where(path => path.IsActive)
            .Select(path => path with
            {
                Source = path.Source with { ModeIndex = Remap(path.Source.ModeIndex) },
                Target = path.Target with { ModeIndex = Remap(path.Target.ModeIndex) },
            })
            .ToList();

        return new DisplayConfiguration(paths, modes);
    }
}
