namespace NTScreenManager.Core.Displays;

public static class OutputTechnologyExtensions
{
    public static string ToDisplayName(this OutputTechnology technology) => technology switch
    {
        OutputTechnology.Vga => "VGA",
        OutputTechnology.SVideo => "S-Video",
        OutputTechnology.CompositeVideo => "vídeo compuesto",
        OutputTechnology.ComponentVideo => "vídeo por componentes",
        OutputTechnology.Dvi => "DVI",
        OutputTechnology.Hdmi => "HDMI",
        OutputTechnology.Sdi => "SDI",
        OutputTechnology.DisplayPortExternal => "DisplayPort",
        OutputTechnology.DisplayPortUsbTunnel => "DisplayPort por USB",
        OutputTechnology.Miracast => "Miracast",
        OutputTechnology.IndirectWired => "USB",
        OutputTechnology.IndirectVirtual => "virtual",
        OutputTechnology.Internal or OutputTechnology.Lvds or OutputTechnology.DisplayPortEmbedded
            or OutputTechnology.UdiEmbedded => "integrada",
        _ => "conector desconocido",
    };
}
