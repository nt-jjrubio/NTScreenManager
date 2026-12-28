using System.Text.Json.Serialization;
using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

public enum DisplayStateKind
{
    [JsonStringEnumMemberName("custom")] Custom,
    [JsonStringEnumMemberName("profile")] Profile,
    [JsonStringEnumMemberName("extended")] Extended,
    [JsonStringEnumMemberName("single")] Single,
}

/// <summary>A qué opción del menú corresponde la configuración actual.</summary>
/// <param name="ProfileId">Solo si es un perfil.</param>
/// <param name="DevicePath">Solo si es «Solo un monitor».</param>
/// <param name="Name">Nombre del perfil o del monitor.</param>
public sealed record DisplayState(DisplayStateKind Kind, Guid? ProfileId = null, string? DevicePath = null, string? Name = null)
{
    /// <summary>
    /// Una opción está activa cuando elegirla no cambiaría nada: se compara la disposición completa.
    /// Si coincide con un perfil, el perfil tiene prioridad.
    /// </summary>
    public static DisplayState Detect(DisplaySnapshot snapshot, LayoutCollection layouts, ProfileCollection profiles)
    {
        if (ProfileCapture.TryFromSnapshot(snapshot) is not { } current)
        {
            return new DisplayState(DisplayStateKind.Custom);
        }

        var profile = profiles.Items.FirstOrDefault(
            item => ProfileComparer.FindDifferences(item.Monitors, current).Count == 0);
        if (profile is not null)
        {
            return new DisplayState(DisplayStateKind.Profile, ProfileId: profile.Id, Name: profile.Name);
        }

        // Con todos activos, la disposición actual es por definición la de «Extender».
        if (MonitorInfo.FromSnapshot(snapshot).All(monitor => monitor.IsActive))
        {
            return new DisplayState(DisplayStateKind.Extended);
        }

        if (current is [var only]
            && SingleMonitor.Resolve(only.DevicePath, snapshot, layouts, profiles) is { } expected
            && ProfileComparer.FindDifferences([expected], current).Count == 0)
        {
            return new DisplayState(DisplayStateKind.Single, DevicePath: only.DevicePath, Name: only.FriendlyName);
        }

        return new DisplayState(DisplayStateKind.Custom);
    }
}
