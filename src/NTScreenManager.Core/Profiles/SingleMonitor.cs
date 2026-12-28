using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>Modo que debe usar un monitor en «Solo este monitor».</summary>
public static class SingleMonitor
{
    /// <summary>
    /// Último modo conocido, colocado en (0,0). Por orden: la disposición de los monitores conectados, el modo
    /// actual si está activo, otra disposición guardada y un perfil.
    /// </summary>
    /// <returns><c>null</c> si no se conoce ninguno.</returns>
    public static ProfileMonitor? Resolve(
        string devicePath, DisplaySnapshot snapshot, LayoutCollection layouts, ProfileCollection profiles)
    {
        IReadOnlyList<ProfileMonitor>?[] sources =
        [
            layouts.Find(MonitorInfo.FromSnapshot(snapshot).Select(monitor => monitor.DevicePath)),
            ProfileCapture.TryFromSnapshot(snapshot),
            .. layouts.Items.Reverse(),
            .. profiles.Items.Select(profile => profile.Monitors),
        ];

        var known = sources
            .SelectMany(monitors => monitors ?? [])
            .FirstOrDefault(monitor => monitor.DevicePath.Equals(devicePath, StringComparison.OrdinalIgnoreCase));
        return known is null ? null : known with { Position = new PixelPoint(0, 0) };
    }
}
