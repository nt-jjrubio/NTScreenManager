namespace NTScreenManager.Core.Displays;

/// <summary>Quita de un volcado lo que identifica al equipo, para poder usarlo como fixture.</summary>
public static class SnapshotAnonymizer
{
    public static DisplaySnapshot Anonymize(DisplaySnapshot snapshot)
    {
        var adapters = snapshot.Paths
            .SelectMany(path => new[] { path.Source.AdapterId, path.Target.AdapterId })
            .Concat(snapshot.Modes.Select(mode => mode.AdapterId))
            .Distinct()
            .OrderBy(id => id.High).ThenBy(id => id.Low)
            .Select((id, index) => (id, replacement: new AdapterId((uint)(0x1000 * (index + 1)), 0)))
            .ToDictionary(pair => pair.id, pair => pair.replacement);

        // El orden no depende de qué monitores estén activos: cada uno conserva su nombre entre volcados.
        var targetNames = snapshot.TargetNames
            .OrderBy(name => name.AdapterId.High).ThenBy(name => name.AdapterId.Low).ThenBy(name => name.Id)
            .Select((name, index) => name with
            {
                AdapterId = adapters[name.AdapterId],
                FriendlyName = name.FriendlyName.Length == 0 ? "" : $"Monitor {index + 1}",
                DevicePath = $@"\\?\DISPLAY#TST{index + 1:D4}#anonimo-{index + 1}",
            })
            .ToList();

        return new DisplaySnapshot(
            snapshot.Paths.Select(path => path with
            {
                Source = path.Source with { AdapterId = adapters[path.Source.AdapterId] },
                Target = path.Target with { AdapterId = adapters[path.Target.AdapterId] },
            }).ToList(),
            snapshot.Modes.Select(mode => mode with { AdapterId = adapters[mode.AdapterId] }).ToList(),
            snapshot.SourceNames.Select(name => name with { AdapterId = adapters[name.AdapterId] }).ToList(),
            targetNames);
    }
}
