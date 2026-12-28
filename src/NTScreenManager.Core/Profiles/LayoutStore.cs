using System.Text.Json;
using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>Guarda las disposiciones de «Extender» en un archivo JSON.</summary>
/// <param name="path">Ruta del archivo.</param>
/// <param name="onCorruptFile">
/// Aviso de que el archivo no se podía leer. Recibe la ruta de la copia donde se ha conservado.
/// </param>
public sealed class LayoutStore(string path, Action<string> onCorruptFile)
{
    private readonly VersionedJsonFile<LayoutCollection> _file = new(
        path,
        "NTScreenManager.Layouts",
        Parse,
        layouts => new LayoutFile(
            VersionedJsonFile<LayoutCollection>.CurrentVersion, layouts.Items.Select(l => new Layout(l)).ToList()),
        () => new LayoutCollection(),
        onCorruptFile);

    public static string DefaultPath { get; } = Path.Combine(ProfileStore.DefaultDirectory, "layouts.json");

    public LayoutCollection Load() => _file.Load();

    /// <summary>Guarda la disposición actual si todos los monitores conectados están activos.</summary>
    /// <remarks>No llamar mientras haya un cambio sin confirmar: se guardaría una disposición que puede revertirse.</remarks>
    public void RememberCurrent(IDisplayApi api)
    {
        // En escritorio remoto las pantallas son las de la sesión, no las del equipo.
        if (api.IsRemoteSession)
        {
            return;
        }

        var snapshot = api.Query();
        var monitors = MonitorInfo.FromSnapshot(snapshot);
        if (monitors.Count >= 2 && monitors.All(monitor => monitor.IsActive)
            && ProfileCapture.TryFromSnapshot(snapshot) is { } layout)
        {
            _file.Update(layouts => layouts.Remember(layout));
        }
    }

    private static LayoutCollection Parse(byte[] json)
    {
        var file = JsonSerializer.Deserialize<LayoutFile>(json, VersionedJsonFile<LayoutCollection>.Options)!;
        if (file.Layouts.Any(layout => layout is null || layout.Monitors.Count == 0 || layout.Monitors.Any(m => m is null)))
        {
            throw new InvalidFileContentException();
        }

        return new LayoutCollection(file.Layouts.Select(layout => layout.Monitors));
    }

    private sealed record Layout(IReadOnlyList<ProfileMonitor> Monitors);

    private sealed record LayoutFile(int Version, IReadOnlyList<Layout> Layouts);
}
