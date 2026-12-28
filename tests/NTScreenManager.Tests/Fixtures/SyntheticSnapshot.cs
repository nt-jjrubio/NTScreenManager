using NTScreenManager.Core.Displays;

namespace NTScreenManager.Tests.Fixtures;

/// <summary>Volcados sintéticos con la misma forma que los de Windows, para cualquier número de monitores.</summary>
internal static class SyntheticSnapshot
{
    private static readonly AdapterId Adapter = new(0x1000, 0);

    /// <param name="connected">Monitores conectados.</param>
    /// <param name="active">Cuántos están activos, empezando por el primero.</param>
    public static DisplaySnapshot Create(int connected, int active)
    {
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
                    modes.Add(new DisplayMode(Adapter, 100 + target, null, new TargetMode(
                        148_500_000, new Rational(67_500, 1), new Rational(60_000, 1_001),
                        new PixelSize(1920, 1080), new PixelSize(2200, 1125), 0, ScanLineOrdering.Progressive)));
                    sourceMode = (uint)modes.Count;
                    modes.Add(new DisplayMode(Adapter, source, new SourceMode(
                        new PixelSize(1920, 1080), DisplayPixelFormat.Bpp32, new PixelPoint((int)source * 1920, 0)), null));
                }

                paths.Add(new DisplayPath(
                    new PathSource(Adapter, source, sourceMode, isActive ? 1u : 0u),
                    new PathTarget(
                        Adapter, 100 + target, targetMode, OutputTechnology.Hdmi, DisplayRotation.None,
                        DisplayScaling.Identity, new Rational(60_000, 1_001), ScanLineOrdering.Progressive,
                        Available: target < connected, isActive ? 1u : 0u),
                    isActive ? DisplayPath.ActiveFlag : 0));
            }
        }

        return new DisplaySnapshot(
            paths,
            modes,
            Enumerable.Range(0, active)
                .Select(i => new SourceName(Adapter, (uint)i, $@"\\.\DISPLAY{i + 1}")).ToList(),
            Enumerable.Range(0, connected)
                .Select(i => new TargetName(
                    Adapter, 100 + (uint)i, $"Monitor {i + 1}", $@"\\?\DISPLAY#SIN{i + 1:D4}#sintetico-{i + 1}",
                    OutputTechnology.Hdmi, (uint)i)).ToList());
    }
}
