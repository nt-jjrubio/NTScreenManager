using NTScreenManager.Core.Displays;

namespace NTScreenManager.Tests.Fixtures;

/// <summary>Todos los volcados, reales y sintéticos, para tests parametrizados.</summary>
internal static class AllFixtures
{
    private static readonly Dictionary<string, Func<DisplaySnapshot>> Snapshots = new()
    {
        ["real-1-de-3-activo"] = () => Fixture.Load("real-1-de-3-activo"),
        ["real-2-de-3-activos"] = () => Fixture.Load("real-2-de-3-activos"),
        ["real-3-activos"] = () => Fixture.Load("real-3-activos"),
        ["real-girado-90"] = () => Fixture.Load("real-girado-90"),
        ["sintetico-1"] = () => SyntheticSnapshot.Create(1, 1),
        ["sintetico-2"] = () => SyntheticSnapshot.Create(2, 2),
        ["sintetico-6"] = () => SyntheticSnapshot.Create(6, 6),
    };

    public static TheoryData<string> Names => [.. Snapshots.Keys];

    public static DisplaySnapshot Load(string name) => Snapshots[name]();
}
