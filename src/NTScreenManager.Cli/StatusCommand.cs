using System.Text.Json;
using NTScreenManager.Core.Displays;
using NTScreenManager.Core.Profiles;

namespace NTScreenManager.Cli;

internal static class StatusCommand
{
    public static int Run(AppData data, string[] options)
    {
        switch (options)
        {
            case []:
                WriteText(Read(data));
                return 0;

            case ["--json"]:
                WriteJson(Read(data));
                return 0;

            case ["--raw"]:
                WriteJson(data.Api.Query());
                return 0;

            case ["--raw", "--anonymize"]:
                WriteJson(SnapshotAnonymizer.Anonymize(data.Api.Query()));
                return 0;

            default:
                Console.Error.WriteLine($"Opciones no válidas para status: {string.Join(' ', options)}");
                return 2;
        }
    }

    private sealed record Status(DisplayState State, IReadOnlyList<MonitorInfo> Monitors);

    private static Status Read(AppData data)
    {
        data.Switcher.RememberLayout();
        var snapshot = data.Api.Query();
        return new Status(
            DisplayState.Detect(snapshot, data.Layouts.Load(), data.Profiles.Load()), MonitorInfo.FromSnapshot(snapshot));
    }

    private static string StateText(DisplayState state) => state.Kind switch
    {
        DisplayStateKind.Profile => $"perfil «{state.Name}»",
        DisplayStateKind.Extended => "extendido",
        DisplayStateKind.Single => $"solo {state.Name}",
        _ => "personalizado",
    };

    private static void WriteJson<T>(T value) =>
        Console.WriteLine(JsonSerializer.Serialize(value, DisplayJson.Options));

    private static void WriteText(Status status)
    {
        var monitors = status.Monitors;
        Console.WriteLine($"Estado: {StateText(status.State)}.");
        Console.WriteLine($"Monitores conectados: {monitors.Count}. Activos: {monitors.Count(m => m.IsActive)}.");

        foreach (var monitor in monitors)
        {
            var state = monitor switch
            {
                { IsPrimary: true } => "activo, principal",
                { IsActive: true } => "activo",
                _ => "apagado",
            };

            Console.WriteLine();
            Console.WriteLine($"{monitor.Name} [{state}]");
            Console.WriteLine($"  Conector:   {monitor.Connector.ToDisplayName()}");

            if (monitor.IsActive)
            {
                Console.WriteLine($"  Resolución: {monitor.DesktopSize?.Width} x {monitor.DesktopSize?.Height}");
                Console.WriteLine($"  Frecuencia: {monitor.Refresh?.ToDouble():0.00} Hz");
                Console.WriteLine($"  Posición:   {monitor.Position?.X}, {monitor.Position?.Y}");
                Console.WriteLine($"  Rotación:   {RotationText(monitor.Rotation)}");
                Console.WriteLine($"  Windows:    {monitor.GdiDeviceName}");
            }

            Console.WriteLine($"  Ruta:       {monitor.DevicePath}");
        }
    }

    private static string RotationText(DisplayRotation? rotation) => rotation switch
    {
        DisplayRotation.None => "ninguna",
        DisplayRotation.Rotate90 => "90°",
        DisplayRotation.Rotate180 => "180°",
        DisplayRotation.Rotate270 => "270°",
        _ => "desconocida",
    };
}
