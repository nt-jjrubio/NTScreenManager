using System.Runtime.CompilerServices;
using Windows.Win32;
using Windows.Win32.Devices.Display;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace NTScreenManager.Core.Displays;

/// <summary>Implementación con la API CCD (Connecting and Configuring Displays) de Windows.</summary>
public sealed class CcdDisplayApi : IDisplayApi
{
    private const int MaxQueryAttempts = 5;

    public DisplaySnapshot Query()
    {
        var (nativePaths, nativeModes) = RetryOnInsufficientBuffer(QueryAllPaths);

        var paths = nativePaths.Select(path => CcdConversions.ToModel(path)).ToList();
        var modes = nativeModes.Select(CcdConversions.ToModel).ToList();

        var sourceNames = paths
            .Where(path => path.IsActive)
            .Select(path => (path.Source.AdapterId, path.Source.Id))
            .Distinct()
            .Select(source => GetSourceName(source.AdapterId, source.Id))
            .ToList();

        var targetNames = paths
            .Where(path => path.Target.Available)
            .Select(path => (path.Target.AdapterId, path.Target.Id))
            .Distinct()
            .Select(target => GetTargetName(target.AdapterId, target.Id))
            .ToList();

        return new DisplaySnapshot(paths, modes, sourceNames, targetNames);
    }

    public bool IsRemoteSession => PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_REMOTESESSION) != 0;

    public void Validate(DisplayConfiguration configuration, bool allowChanges) =>
        Set(configuration, SET_DISPLAY_CONFIG_FLAGS.SDC_VALIDATE, allowChanges);

    public void Apply(DisplayConfiguration configuration, bool allowChanges) =>
        Set(configuration, SET_DISPLAY_CONFIG_FLAGS.SDC_APPLY, allowChanges);

    // SDC_SAVE_TO_DATABASE exige SDC_APPLY. Al ser la configuración activa, Windows no cambia de modo.
    public void SaveToWindows(DisplayConfiguration active) => Set(
        active,
        SET_DISPLAY_CONFIG_FLAGS.SDC_APPLY | SET_DISPLAY_CONFIG_FLAGS.SDC_SAVE_TO_DATABASE,
        allowChanges: false);

    public void ValidateExtend() =>
        SetTopology(SET_DISPLAY_CONFIG_FLAGS.SDC_VALIDATE | SET_DISPLAY_CONFIG_FLAGS.SDC_TOPOLOGY_EXTEND);

    public void ApplyExtend() =>
        SetTopology(SET_DISPLAY_CONFIG_FLAGS.SDC_APPLY | SET_DISPLAY_CONFIG_FLAGS.SDC_TOPOLOGY_EXTEND);

    public void ApplySavedByWindows() =>
        SetTopology(SET_DISPLAY_CONFIG_FLAGS.SDC_APPLY | SET_DISPLAY_CONFIG_FLAGS.SDC_USE_DATABASE_CURRENT);

    private static void SetTopology(SET_DISPLAY_CONFIG_FLAGS flags) =>
        ThrowIfFailed(nameof(PInvoke.SetDisplayConfig), PInvoke.SetDisplayConfig([], [], flags));

    private static void Set(DisplayConfiguration configuration, SET_DISPLAY_CONFIG_FLAGS action, bool allowChanges)
    {
        if (!configuration.Paths.Any(path => path.IsActive))
        {
            throw new ArgumentException("La configuración no deja ningún monitor activo.", nameof(configuration));
        }

        var flags = action | SET_DISPLAY_CONFIG_FLAGS.SDC_USE_SUPPLIED_DISPLAY_CONFIG;
        if (allowChanges)
        {
            flags |= SET_DISPLAY_CONFIG_FLAGS.SDC_ALLOW_CHANGES;
        }

        var paths = configuration.Paths.Select(CcdConversions.ToNative).ToArray();
        var modes = configuration.Modes.Select(CcdConversions.ToNative).ToArray();
        ThrowIfFailed(nameof(PInvoke.SetDisplayConfig), PInvoke.SetDisplayConfig(paths, modes, flags));
    }

    private static (WIN32_ERROR, (DISPLAYCONFIG_PATH_INFO[], DISPLAYCONFIG_MODE_INFO[])) QueryAllPaths()
    {
        const QUERY_DISPLAY_CONFIG_FLAGS flags = QUERY_DISPLAY_CONFIG_FLAGS.QDC_ALL_PATHS;

        var error = PInvoke.GetDisplayConfigBufferSizes(flags, out var pathCount, out var modeCount);
        ThrowIfFailed(nameof(PInvoke.GetDisplayConfigBufferSizes), (int)error);

        var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
        var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
        error = PInvoke.QueryDisplayConfig(flags, ref pathCount, paths, ref modeCount, modes);

        // Los contadores vuelven con el número real de elementos, que puede ser menor que el reservado.
        return error == WIN32_ERROR.ERROR_SUCCESS
            ? (error, (paths[..(int)pathCount], modes[..(int)modeCount]))
            : (error, ([], []));
    }

    /// <summary>
    /// La configuración puede cambiar entre pedir los tamaños y leer los datos: en ese caso se repiten ambas llamadas.
    /// </summary>
    internal static T RetryOnInsufficientBuffer<T>(Func<(WIN32_ERROR Error, T Result)> query)
    {
        for (var attempt = 1; ; attempt++)
        {
            var (error, result) = query();
            if (error == WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER && attempt < MaxQueryAttempts)
            {
                continue;
            }

            ThrowIfFailed(nameof(PInvoke.QueryDisplayConfig), (int)error);
            return result;
        }
    }

    private static SourceName GetSourceName(AdapterId adapterId, uint id)
    {
        var request = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
        request.header.type = DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME;
        request.header.size = (uint)Unsafe.SizeOf<DISPLAYCONFIG_SOURCE_DEVICE_NAME>();
        request.header.adapterId = CcdConversions.ToNative(adapterId);
        request.header.id = id;

        ThrowIfFailed(nameof(PInvoke.DisplayConfigGetDeviceInfo), GetDeviceInfo(ref request));
        return new SourceName(adapterId, id, request.viewGdiDeviceName.ToString());
    }

    private static TargetName GetTargetName(AdapterId adapterId, uint id)
    {
        var request = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
        request.header.type = DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME;
        request.header.size = (uint)Unsafe.SizeOf<DISPLAYCONFIG_TARGET_DEVICE_NAME>();
        request.header.adapterId = CcdConversions.ToNative(adapterId);
        request.header.id = id;

        ThrowIfFailed(nameof(PInvoke.DisplayConfigGetDeviceInfo), GetDeviceInfo(ref request));
        return new TargetName(
            adapterId,
            id,
            request.monitorFriendlyDeviceName.ToString(),
            request.monitorDevicePath.ToString(),
            (OutputTechnology)request.outputTechnology,
            request.connectorInstance);
    }

    // Windows escribe la estructura entera a partir de la cabecera, así que hay que pasar el puntero
    // a la estructura completa y no una referencia a la cabecera.
    private static unsafe int GetDeviceInfo<T>(ref T request)
        where T : unmanaged
    {
        fixed (T* pointer = &request)
        {
            return PInvoke.DisplayConfigGetDeviceInfo((DISPLAYCONFIG_DEVICE_INFO_HEADER*)pointer);
        }
    }

    private static void ThrowIfFailed(string function, int error)
    {
        if (error != (int)WIN32_ERROR.ERROR_SUCCESS)
        {
            throw new DisplayApiException(function, error);
        }
    }
}
