using NTScreenManager.Core.Displays;

namespace NTScreenManager.Tests.Fixtures;

/// <summary>Volcados sintéticos con la misma forma que los de Windows, para cualquier número de monitores.</summary>
internal static class SyntheticSnapshot
{
    /// <param name="connected">Monitores conectados.</param>
    /// <param name="active">Cuántos están activos, empezando por el primero.</param>
    /// <param name="adapter">LUID del adaptador.</param>
    /// <param name="first">Número del primer monitor, para combinar varios adaptadores.</param>
    public static DisplaySnapshot Create(int connected, int active, uint adapter = 0x1000, int first = 1)
    {
        var adapterId = new AdapterId(adapter, 0);
        var modes = new List<DisplayMode>();
        var paths = new List<DisplayPath>();

        // Como Windows: cada target se combina con todos los sources, y sobra un target sin monitor.
        for (uint target = 0; target <= connected; target++)
        {
            for (uint source = 0; source < connected; source++)
            {
                var isActive = source == target && target < active;
                var sourceMode = DisplayPath.NoMode;
                var targetMode = DisplayPath.NoMode;

                if (isActive)
                {
                    targetMode = (uint)modes.Count;
                    modes.Add(new DisplayMode(adapterId, 100 + target, null, new TargetMode(
                        148_500_000, new Rational(67_500, 1), new Rational(60_000, 1_001),
                        new PixelSize(1920, 1080), new PixelSize(2200, 1125), 0, ScanLineOrdering.Progressive)));
                    sourceMode = (uint)modes.Count;
                    modes.Add(new DisplayMode(adapterId, source, new SourceMode(
                        new PixelSize(1920, 1080), DisplayPixelFormat.Bpp32, new PixelPoint(((int)source + first - 1) * 1920, 0)), null));
                }

                paths.Add(new DisplayPath(
                    new PathSource(adapterId, source, sourceMode, isActive ? 1u : 0u),
                    new PathTarget(
                        adapterId, 100 + target, targetMode, OutputTechnology.Hdmi, DisplayRotation.None,
                        DisplayScaling.Identity, new Rational(60_000, 1_001), ScanLineOrdering.Progressive,
                        Available: target < connected, isActive ? 1u : 0u),
                    isActive ? DisplayPath.ActiveFlag : 0));
            }
        }

        return new DisplaySnapshot(
            paths,
            modes,
            Enumerable.Range(0, active)
                .Select(i => new SourceName(adapterId, (uint)i, $@"\\.\DISPLAY{i + first}")).ToList(),
            Enumerable.Range(0, connected)
                .Select(i => new TargetName(
                    adapterId, 100 + (uint)i, $"Monitor {i + first}", $@"\\?\DISPLAY#SIN{i + first:D4}#sintetico-{i + first}",
                    OutputTechnology.Hdmi, (uint)i)).ToList());
    }

    /// <summary>Todos los monitores activos muestran el mismo source.</summary>
    public static DisplaySnapshot Mirror(DisplaySnapshot snapshot)
    {
        var source = snapshot.Paths.First(p => p.IsActive).Source;
        return snapshot with { Paths = snapshot.Paths.Select(p => p.IsActive ? p with { Source = source } : p).ToList() };
    }

    /// <summary>Une los volcados de dos adaptadores.</summary>
    public static DisplaySnapshot Combine(DisplaySnapshot a, DisplaySnapshot b)
    {
        uint Shift(uint index) => index == DisplayPath.NoMode ? index : index + (uint)a.Modes.Count;

        return new DisplaySnapshot(
            [.. a.Paths, .. b.Paths.Select(p => p with
            {
                Source = p.Source with { ModeIndex = Shift(p.Source.ModeIndex) },
                Target = p.Target with { ModeIndex = Shift(p.Target.ModeIndex) },
            })],
            [.. a.Modes, .. b.Modes],
            [.. a.SourceNames, .. b.SourceNames],
            [.. a.TargetNames, .. b.TargetNames]);
    }

    /// <summary>Los mismos monitores con otros identificadores, como tras reiniciar.</summary>
    public static DisplaySnapshot AfterReboot(DisplaySnapshot s)
    {
        static AdapterId Adapter(AdapterId id) => new(id.Low + 0x777, id.High + 1);
        static uint Target(uint id) => id + 5000;

        return new DisplaySnapshot(
            s.Paths.Select(p => p with
            {
                Source = p.Source with { AdapterId = Adapter(p.Source.AdapterId) },
                Target = p.Target with { AdapterId = Adapter(p.Target.AdapterId), Id = Target(p.Target.Id) },
            }).ToList(),
            s.Modes.Select(m => m with { AdapterId = Adapter(m.AdapterId), Id = m.Target is null ? m.Id : Target(m.Id) }).ToList(),
            s.SourceNames.Select(n => n with { AdapterId = Adapter(n.AdapterId) }).ToList(),
            s.TargetNames.Select(n => n with { AdapterId = Adapter(n.AdapterId), Id = Target(n.Id) }).ToList());
    }
}
