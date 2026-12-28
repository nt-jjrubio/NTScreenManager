using NTScreenManager.Core.Displays;
using NTScreenManager.Tests.Fixtures;
using Windows.Win32.Foundation;

namespace NTScreenManager.Tests;

public class InteropTests
{
    [Fact]
    public void Las_estructuras_nativas_conservan_todos_los_datos()
    {
        var snapshot = Fixture.Load("real-3-activos");

        Assert.All(snapshot.Paths, path => Assert.Equal(path, CcdConversions.ToModel(CcdConversions.ToNative(path))));
        Assert.All(snapshot.Modes, mode => Assert.Equal(mode, CcdConversions.ToModel(CcdConversions.ToNative(mode))));
    }

    [Fact]
    public void Reintenta_si_la_configuracion_cambia_entre_las_dos_llamadas()
    {
        var calls = 0;

        var result = CcdDisplayApi.RetryOnInsufficientBuffer(() =>
            ++calls < 3 ? (WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER, "") : (WIN32_ERROR.ERROR_SUCCESS, "leído"));

        Assert.Equal("leído", result);
        Assert.Equal(3, calls);
    }

    [Fact]
    public void No_reintenta_sin_fin()
    {
        var exception = Assert.Throws<DisplayApiException>(() =>
            CcdDisplayApi.RetryOnInsufficientBuffer(() => (WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER, 0)));

        Assert.Equal((int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER, exception.ErrorCode);
    }
}
