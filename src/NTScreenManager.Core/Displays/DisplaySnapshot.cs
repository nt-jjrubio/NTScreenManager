using System.Text.Json.Serialization;

namespace NTScreenManager.Core.Displays;

public readonly record struct PixelPoint(int X, int Y);

public readonly record struct PixelSize(uint Width, uint Height)
{
    /// <summary>Tamaño que ocupa en el escritorio tras aplicar la rotación.</summary>
    public PixelSize Rotated(DisplayRotation rotation) =>
        rotation is DisplayRotation.Rotate90 or DisplayRotation.Rotate270 ? new PixelSize(Height, Width) : this;
}

/// <summary>Fracción, tal como la da Windows. No se redondea.</summary>
public readonly record struct Rational(uint Numerator, uint Denominator)
{
    public double ToDouble() => Denominator == 0 ? 0 : (double)Numerator / Denominator;
}

/// <summary>LUID del adaptador gráfico. Puede cambiar entre arranques.</summary>
public readonly record struct AdapterId(uint Low, int High);

public sealed record PathSource(AdapterId AdapterId, uint Id, uint ModeIndex, uint StatusFlags);

public sealed record PathTarget(
    AdapterId AdapterId,
    uint Id,
    uint ModeIndex,
    OutputTechnology OutputTechnology,
    DisplayRotation Rotation,
    DisplayScaling Scaling,
    Rational RefreshRate,
    ScanLineOrdering ScanLineOrdering,
    bool Available,
    uint StatusFlags);

/// <summary>Combinación de un source (escritorio) y un target (salida de vídeo).</summary>
public sealed record DisplayPath(PathSource Source, PathTarget Target, uint Flags)
{
    /// <summary>DISPLAYCONFIG_PATH_ACTIVE</summary>
    public const uint ActiveFlag = 0x1;

    /// <summary>DISPLAYCONFIG_PATH_MODE_IDX_INVALID</summary>
    public const uint NoMode = 0xFFFFFFFF;

    [JsonIgnore]
    public bool IsActive => (Flags & ActiveFlag) != 0;
}

/// <summary>
/// Modo del escritorio. En un monitor girado, la resolución es la de antes de girar.
/// </summary>
public sealed record SourceMode(PixelSize Resolution, DisplayPixelFormat PixelFormat, PixelPoint Position);

/// <summary>DISPLAYCONFIG_VIDEO_SIGNAL_INFO completo.</summary>
public sealed record TargetMode(
    ulong PixelRate,
    Rational HSyncFreq,
    Rational VSyncFreq,
    PixelSize ActiveSize,
    PixelSize TotalSize,
    uint VideoStandard,
    ScanLineOrdering ScanLineOrdering);

/// <summary>Modo de un source o de un target: solo uno de los dos tiene valor.</summary>
public sealed record DisplayMode(AdapterId AdapterId, uint Id, SourceMode? Source, TargetMode? Target);

public sealed record SourceName(AdapterId AdapterId, uint Id, string GdiDeviceName);

public sealed record TargetName(
    AdapterId AdapterId,
    uint Id,
    string FriendlyName,
    string DevicePath,
    OutputTechnology OutputTechnology,
    uint ConnectorInstance);

/// <summary>Volcado de lo que devuelve Windows, con los nombres ya consultados.</summary>
public sealed record DisplaySnapshot(
    IReadOnlyList<DisplayPath> Paths,
    IReadOnlyList<DisplayMode> Modes,
    IReadOnlyList<SourceName> SourceNames,
    IReadOnlyList<TargetName> TargetNames);
