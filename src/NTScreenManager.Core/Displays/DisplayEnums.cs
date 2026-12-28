using System.Text.Json.Serialization;

namespace NTScreenManager.Core.Displays;

// Los valores numéricos coinciden con los de la API de Windows (wingdi.h).

public enum DisplayRotation
{
    [JsonStringEnumMemberName("none")] None = 1,
    [JsonStringEnumMemberName("rotate90")] Rotate90 = 2,
    [JsonStringEnumMemberName("rotate180")] Rotate180 = 3,
    [JsonStringEnumMemberName("rotate270")] Rotate270 = 4,
}

/// <summary>Ajuste de imagen de la gráfica. No es la escala (DPI) de Windows.</summary>
public enum DisplayScaling
{
    [JsonStringEnumMemberName("identity")] Identity = 1,
    [JsonStringEnumMemberName("centered")] Centered = 2,
    [JsonStringEnumMemberName("stretched")] Stretched = 3,
    [JsonStringEnumMemberName("aspectRatioCenteredMax")] AspectRatioCenteredMax = 4,
    [JsonStringEnumMemberName("custom")] Custom = 5,
    [JsonStringEnumMemberName("preferred")] Preferred = 128,
}

public enum DisplayPixelFormat
{
    [JsonStringEnumMemberName("8bpp")] Bpp8 = 1,
    [JsonStringEnumMemberName("16bpp")] Bpp16 = 2,
    [JsonStringEnumMemberName("24bpp")] Bpp24 = 3,
    [JsonStringEnumMemberName("32bpp")] Bpp32 = 4,
    [JsonStringEnumMemberName("nonGdi")] NonGdi = 5,
}

public enum ScanLineOrdering
{
    [JsonStringEnumMemberName("unspecified")] Unspecified = 0,
    [JsonStringEnumMemberName("progressive")] Progressive = 1,
    [JsonStringEnumMemberName("interlacedUpperFieldFirst")] InterlacedUpperFieldFirst = 2,
    [JsonStringEnumMemberName("interlacedLowerFieldFirst")] InterlacedLowerFieldFirst = 3,
}

public enum OutputTechnology
{
    [JsonStringEnumMemberName("other")] Other = -1,
    [JsonStringEnumMemberName("vga")] Vga = 0,
    [JsonStringEnumMemberName("sVideo")] SVideo = 1,
    [JsonStringEnumMemberName("compositeVideo")] CompositeVideo = 2,
    [JsonStringEnumMemberName("componentVideo")] ComponentVideo = 3,
    [JsonStringEnumMemberName("dvi")] Dvi = 4,
    [JsonStringEnumMemberName("hdmi")] Hdmi = 5,
    [JsonStringEnumMemberName("lvds")] Lvds = 6,
    [JsonStringEnumMemberName("dJpn")] DJpn = 8,
    [JsonStringEnumMemberName("sdi")] Sdi = 9,
    [JsonStringEnumMemberName("displayPortExternal")] DisplayPortExternal = 10,
    [JsonStringEnumMemberName("displayPortEmbedded")] DisplayPortEmbedded = 11,
    [JsonStringEnumMemberName("udiExternal")] UdiExternal = 12,
    [JsonStringEnumMemberName("udiEmbedded")] UdiEmbedded = 13,
    [JsonStringEnumMemberName("sdtvDongle")] SdtvDongle = 14,
    [JsonStringEnumMemberName("miracast")] Miracast = 15,
    [JsonStringEnumMemberName("indirectWired")] IndirectWired = 16,
    [JsonStringEnumMemberName("indirectVirtual")] IndirectVirtual = 17,
    [JsonStringEnumMemberName("displayPortUsbTunnel")] DisplayPortUsbTunnel = 18,
    [JsonStringEnumMemberName("internal")] Internal = int.MinValue,
}
