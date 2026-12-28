using NTScreenManager.Core.Displays;

namespace NTScreenManager.Tests.Fixtures;

/// <summary>Simula Windows en memoria y anota las llamadas.</summary>
internal sealed class FakeDisplayApi(DisplaySnapshot snapshot) : IDisplayApi
{
    public List<string> Calls { get; } = [];

    public DisplaySnapshot Current { get; private set; } = snapshot;

    public bool IsRemoteSession { get; init; }

    /// <summary>Código de error de cada validación. 0 si se acepta.</summary>
    public Func<DisplayConfiguration, bool, int> ValidationError { get; set; } = (_, _) => 0;

    /// <summary>Lo que Windows cambia por su cuenta con SDC_ALLOW_CHANGES.</summary>
    public Func<DisplayConfiguration, DisplayConfiguration> Adjust { get; set; } = c => c;

    public Action BeforeQuery { get; set; } = () => { };

    public DisplaySnapshot Query()
    {
        BeforeQuery();
        return Current;
    }

    public void Validate(DisplayConfiguration configuration, bool allowChanges)
    {
        Calls.Add(allowChanges ? "validar con cambios" : "validar");
        var error = ValidationError(configuration, allowChanges);
        if (error != 0)
        {
            throw new DisplayApiException("SetDisplayConfig", error);
        }
    }

    public void Apply(DisplayConfiguration configuration, bool allowChanges)
    {
        Calls.Add(allowChanges ? "aplicar con cambios" : "aplicar");
        var applied = allowChanges ? Adjust(configuration) : configuration;

        // Como Windows, cada ruta que no se entrega queda inactiva.
        Current = Current with
        {
            Modes = applied.Modes,
            Paths = Current.Paths.Select(path =>
                applied.Paths.SingleOrDefault(p => SameEnds(p, path)) ?? path with
                {
                    Flags = 0,
                    Source = path.Source with { ModeIndex = DisplayPath.NoMode },
                    Target = path.Target with { ModeIndex = DisplayPath.NoMode },
                }).ToList(),
        };
    }

    /// <summary>Resultado de extender con la disposición que elige Windows.</summary>
    public Func<DisplaySnapshot, DisplaySnapshot> Extend { get; set; } = s => s;

    /// <summary>Si es distinto de 0, guardar en Windows falla.</summary>
    public int SaveError { get; set; }

    public void SaveToWindows(DisplayConfiguration active)
    {
        Calls.Add("guardar en Windows");
        if (SaveError != 0)
        {
            throw new DisplayApiException("SetDisplayConfig", SaveError);
        }
    }

    public void ValidateExtend() => Calls.Add("validar extender");

    public void ApplyExtend()
    {
        Calls.Add("extender");
        Current = Extend(Current);
    }

    public void ApplySavedByWindows() => Calls.Add("restaurar la de Windows");

    private static bool SameEnds(DisplayPath a, DisplayPath b) =>
        (a.Source.AdapterId, a.Source.Id, a.Target.AdapterId, a.Target.Id)
        == (b.Source.AdapterId, b.Source.Id, b.Target.AdapterId, b.Target.Id);
}
