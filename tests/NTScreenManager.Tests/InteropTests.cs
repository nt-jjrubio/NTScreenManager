using Windows.Win32.Devices.Display;

namespace NTScreenManager.Tests;

public class InteropTests
{
    // No llama a la API: solo comprueba que CsWin32 genera los tipos en Core.
    [Fact]
    public void CsWin32_genera_las_opciones_de_SetDisplayConfig()
    {
        Assert.Equal(0x40u, (uint)SET_DISPLAY_CONFIG_FLAGS.SDC_VALIDATE);
        Assert.Equal(0x80u, (uint)SET_DISPLAY_CONFIG_FLAGS.SDC_APPLY);
    }
}
