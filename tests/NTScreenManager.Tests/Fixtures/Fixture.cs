using System.Text.Json;
using NTScreenManager.Core.Displays;

namespace NTScreenManager.Tests.Fixtures;

internal static class Fixture
{
    /// <summary>Carga un volcado real anonimizado de Fixtures/, sin la extensión.</summary>
    public static DisplaySnapshot Load(string name)
    {
        using var stream = typeof(Fixture).Assembly.GetManifestResourceStream(name)
            ?? throw new ArgumentException($"No existe el fixture {name}.", nameof(name));
        return JsonSerializer.Deserialize<DisplaySnapshot>(stream, DisplayJson.Options)!;
    }
}
