using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <param name="Description">Monitores del perfil.</param>
/// <param name="MissingMonitors">Monitores sin conectar. Si hay alguno, el perfil no se puede aplicar.</param>
public sealed record ProfileOption(Guid Id, string Name, string Description, IReadOnlyList<string> MissingMonitors);

/// <param name="Label">Nombre del monitor, numerado si hay varios iguales.</param>
/// <param name="Description">Modo que se usará, o vacío si no se conoce.</param>
public sealed record MonitorOption(string DevicePath, string Label, string Description);

/// <summary>Lo que se puede elegir ahora mismo y qué está activo.</summary>
/// <param name="Monitors">Opciones de «Solo un monitor». Vacío si solo hay uno conectado, igual que «Extender».</param>
public sealed record MenuState(
    DisplayState Current,
    IReadOnlyList<ProfileOption> Profiles,
    IReadOnlyList<MonitorOption> Monitors)
{
    public static MenuState Create(DisplaySnapshot snapshot, LayoutCollection layouts, ProfileCollection profiles)
    {
        var connected = MonitorInfo.FromSnapshot(snapshot);
        return new MenuState(
            DisplayState.Detect(snapshot, layouts, profiles),
            profiles.Items.Select(profile => new ProfileOption(
                profile.Id,
                profile.Name,
                string.Join(", ", profile.Monitors.Select(monitor => monitor.FriendlyName)),
                ConfigurationBuilder.FindMissing(profile.Monitors, snapshot).Select(m => m.FriendlyName).ToList())).ToList(),
            connected.Count < 2 ? [] : CreateMonitors(connected, snapshot, layouts, profiles));
    }

    private static List<MonitorOption> CreateMonitors(
        IReadOnlyList<MonitorInfo> connected, DisplaySnapshot snapshot, LayoutCollection layouts, ProfileCollection profiles)
    {
        // El orden de Windows depende de qué monitores estén activos. Este es estable.
        return connected
            .GroupBy(monitor => monitor.Name)
            .OrderBy(group => group.Key, StringComparer.CurrentCultureIgnoreCase)
            .SelectMany(group => group
                .OrderBy(monitor => monitor.DevicePath, StringComparer.OrdinalIgnoreCase)
                .Select((monitor, index) => new MonitorOption(
                    monitor.DevicePath,
                    group.Count() == 1 ? monitor.Name : $"{monitor.Name} ({index + 1})",
                    Describe(SingleMonitor.Resolve(monitor.DevicePath, snapshot, layouts, profiles)))))
            .ToList();
    }

    private static string Describe(ProfileMonitor? monitor)
    {
        if (monitor is null)
        {
            return "";
        }

        var size = monitor.Resolution.Rotated(monitor.Rotation);
        return $"{size.Width} x {size.Height}, {monitor.Refresh.ToDouble():0.##} Hz";
    }
}
