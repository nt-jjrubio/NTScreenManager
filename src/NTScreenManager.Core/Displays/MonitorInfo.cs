namespace NTScreenManager.Core.Displays;

/// <summary>Un monitor conectado. Los datos de imagen solo existen si está activo.</summary>
public sealed record MonitorInfo(
    string Name,
    string DevicePath,
    OutputTechnology Connector,
    bool IsActive,
    bool IsPrimary,
    string? GdiDeviceName,
    PixelPoint? Position,
    PixelSize? Resolution,
    Rational? Refresh,
    DisplayRotation? Rotation)
{
    /// <summary>
    /// Espacio que ocupa en el escritorio. <see cref="Resolution"/> es la de antes de girar, como la da Windows.
    /// </summary>
    public PixelSize? DesktopSize => Rotation is { } rotation ? Resolution?.Rotated(rotation) : Resolution;

    /// <summary>
    /// Reduce el volcado a un elemento por monitor conectado. Windows devuelve una ruta por cada
    /// combinación posible de source y target, así que el mismo monitor aparece muchas veces.
    /// </summary>
    public static IReadOnlyList<MonitorInfo> FromSnapshot(DisplaySnapshot snapshot) =>
        snapshot.Paths
            .Where(path => path.Target.Available)
            .GroupBy(path => (path.Target.AdapterId, path.Target.Id))
            .Select(group => Create(snapshot, group.FirstOrDefault(path => path.IsActive) ?? group.First()))
            .ToList();

    private static MonitorInfo Create(DisplaySnapshot snapshot, DisplayPath path)
    {
        var (source, target) = (path.Source, path.Target);
        var name = snapshot.TargetNames.First(n => n.AdapterId == target.AdapterId && n.Id == target.Id);
        var friendlyName = DisplayName(name, target.OutputTechnology);

        if (!path.IsActive)
        {
            return new MonitorInfo(
                friendlyName, name.DevicePath, target.OutputTechnology, false, false, null, null, null, null, null);
        }

        var sourceMode = FindMode(snapshot, source.ModeIndex)?.Source;
        var targetMode = FindMode(snapshot, target.ModeIndex)?.Target;
        return new MonitorInfo(
            friendlyName,
            name.DevicePath,
            target.OutputTechnology,
            IsActive: true,
            IsPrimary: sourceMode?.Position == new PixelPoint(0, 0),
            snapshot.SourceNames.FirstOrDefault(n => n.AdapterId == source.AdapterId && n.Id == source.Id)?.GdiDeviceName,
            sourceMode?.Position,
            sourceMode?.Resolution,
            targetMode?.VSyncFreq ?? target.RefreshRate,
            target.Rotation);
    }

    /// <summary>Nombre del monitor o, si Windows no lo da, uno genérico con el conector.</summary>
    internal static string DisplayName(TargetName? name, OutputTechnology connector) =>
        string.IsNullOrWhiteSpace(name?.FriendlyName) ? GenericName(connector) : name.FriendlyName;

    private static DisplayMode? FindMode(DisplaySnapshot snapshot, uint index) =>
        index < snapshot.Modes.Count ? snapshot.Modes[(int)index] : null;

    private static string GenericName(OutputTechnology connector) => connector switch
    {
        OutputTechnology.Internal or OutputTechnology.Lvds or OutputTechnology.DisplayPortEmbedded
            or OutputTechnology.UdiEmbedded => "Pantalla integrada",
        _ => $"Monitor ({connector.ToDisplayName()})",
    };
}
