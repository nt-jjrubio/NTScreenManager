using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

public static class ProfileComparer
{
    /// <summary>Diferencias entre un perfil y la configuración activa, en texto para el usuario.</summary>
    /// <returns>Una lista vacía si coinciden por completo.</returns>
    public static IReadOnlyList<string> FindDifferences(
        IReadOnlyList<ProfileMonitor> expected, IReadOnlyList<ProfileMonitor> actual)
    {
        var differences = new List<string>();

        foreach (var monitor in expected)
        {
            var current = actual.FirstOrDefault(other => SameMonitor(monitor, other));
            if (current is null)
            {
                differences.Add($"{monitor.FriendlyName}: está apagado.");
                continue;
            }

            void Compare<T>(string what, T wanted, T found, Func<T, string> format)
            {
                if (!EqualityComparer<T>.Default.Equals(wanted, found))
                {
                    differences.Add($"{monitor.FriendlyName}: {what} {format(found)} en lugar de {format(wanted)}.");
                }
            }

            Compare("posición", monitor.Position, current.Position, p => $"{p.X}, {p.Y}");
            Compare("resolución", monitor.Resolution, current.Resolution, r => $"{r.Width} x {r.Height}");
            Compare("rotación", monitor.Rotation, current.Rotation, r => $"{((int)r - 1) * 90}°");
            Compare("ajuste de imagen", monitor.Scaling, current.Scaling, s => s.ToString());

            // La misma frecuencia puede venir como fracciones distintas.
            if (Math.Abs(monitor.Refresh.ToDouble() - current.Refresh.ToDouble()) > 0.005)
            {
                Compare("frecuencia", monitor.Refresh, current.Refresh, f => $"{f.ToDouble():0.00} Hz");
            }
        }

        differences.AddRange(actual
            .Where(monitor => !expected.Any(other => SameMonitor(monitor, other)))
            .Select(monitor => $"{monitor.FriendlyName}: está encendido y no forma parte del perfil."));

        return differences;
    }

    private static bool SameMonitor(ProfileMonitor a, ProfileMonitor b) =>
        a.DevicePath.Equals(b.DevicePath, StringComparison.OrdinalIgnoreCase);
}
