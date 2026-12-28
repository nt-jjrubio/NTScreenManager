using Windows.Win32.Devices.Display;
using Windows.Win32.Foundation;

namespace NTScreenManager.Core.Displays;

/// <summary>Conversión sin pérdidas entre las estructuras de Windows y los modelos.</summary>
internal static class CcdConversions
{
    public static DisplayPath ToModel(in DISPLAYCONFIG_PATH_INFO path)
    {
        var source = path.sourceInfo;
        var target = path.targetInfo;
        return new DisplayPath(
            new PathSource(ToModel(source.adapterId), source.id, source.modeInfoIdx, source.statusFlags),
            new PathTarget(
                ToModel(target.adapterId),
                target.id,
                target.modeInfoIdx,
                (OutputTechnology)target.outputTechnology,
                (DisplayRotation)target.rotation,
                (DisplayScaling)target.scaling,
                ToModel(target.refreshRate),
                (ScanLineOrdering)target.scanLineOrdering,
                target.targetAvailable,
                target.statusFlags),
            path.flags);
    }

    public static DISPLAYCONFIG_PATH_INFO ToNative(DisplayPath path)
    {
        var native = new DISPLAYCONFIG_PATH_INFO { flags = path.Flags };

        native.sourceInfo.adapterId = ToNative(path.Source.AdapterId);
        native.sourceInfo.id = path.Source.Id;
        native.sourceInfo.modeInfoIdx = path.Source.ModeIndex;
        native.sourceInfo.statusFlags = path.Source.StatusFlags;

        native.targetInfo.adapterId = ToNative(path.Target.AdapterId);
        native.targetInfo.id = path.Target.Id;
        native.targetInfo.modeInfoIdx = path.Target.ModeIndex;
        native.targetInfo.outputTechnology = (DISPLAYCONFIG_VIDEO_OUTPUT_TECHNOLOGY)path.Target.OutputTechnology;
        native.targetInfo.rotation = (DISPLAYCONFIG_ROTATION)path.Target.Rotation;
        native.targetInfo.scaling = (DISPLAYCONFIG_SCALING)path.Target.Scaling;
        native.targetInfo.refreshRate = ToNative(path.Target.RefreshRate);
        native.targetInfo.scanLineOrdering = (DISPLAYCONFIG_SCANLINE_ORDERING)path.Target.ScanLineOrdering;
        native.targetInfo.targetAvailable = path.Target.Available;
        native.targetInfo.statusFlags = path.Target.StatusFlags;

        return native;
    }

    public static DisplayMode ToModel(DISPLAYCONFIG_MODE_INFO mode)
    {
        SourceMode? source = null;
        TargetMode? target = null;

        switch (mode.infoType)
        {
            case DISPLAYCONFIG_MODE_INFO_TYPE.DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE:
                source = new SourceMode(
                    new PixelSize(mode.sourceMode.width, mode.sourceMode.height),
                    (DisplayPixelFormat)mode.sourceMode.pixelFormat,
                    new PixelPoint(mode.sourceMode.position.x, mode.sourceMode.position.y));
                break;

            case DISPLAYCONFIG_MODE_INFO_TYPE.DISPLAYCONFIG_MODE_INFO_TYPE_TARGET:
                var signal = mode.targetMode.targetVideoSignalInfo;
                target = new TargetMode(
                    signal.pixelRate,
                    ToModel(signal.hSyncFreq),
                    ToModel(signal.vSyncFreq),
                    new PixelSize(signal.activeSize.cx, signal.activeSize.cy),
                    new PixelSize(signal.totalSize.cx, signal.totalSize.cy),
                    signal.videoStandard,
                    (ScanLineOrdering)signal.scanLineOrdering);
                break;

            // Los demás tipos solo aparecen con QDC_VIRTUAL_MODE_AWARE, que no se usa.
            default:
                throw new NotSupportedException($"Tipo de modo de pantalla desconocido: {mode.infoType}.");
        }

        return new DisplayMode(ToModel(mode.adapterId), mode.id, source, target);
    }

    public static DISPLAYCONFIG_MODE_INFO ToNative(DisplayMode mode)
    {
        var native = new DISPLAYCONFIG_MODE_INFO { adapterId = ToNative(mode.AdapterId), id = mode.Id };

        if (mode.Source is { } source)
        {
            native.infoType = DISPLAYCONFIG_MODE_INFO_TYPE.DISPLAYCONFIG_MODE_INFO_TYPE_SOURCE;
            native.sourceMode.width = source.Resolution.Width;
            native.sourceMode.height = source.Resolution.Height;
            native.sourceMode.pixelFormat = (DISPLAYCONFIG_PIXELFORMAT)source.PixelFormat;
            native.sourceMode.position.x = source.Position.X;
            native.sourceMode.position.y = source.Position.Y;
        }
        else if (mode.Target is { } target)
        {
            native.infoType = DISPLAYCONFIG_MODE_INFO_TYPE.DISPLAYCONFIG_MODE_INFO_TYPE_TARGET;
            ref var signal = ref native.targetMode.targetVideoSignalInfo;
            signal.pixelRate = target.PixelRate;
            signal.hSyncFreq = ToNative(target.HSyncFreq);
            signal.vSyncFreq = ToNative(target.VSyncFreq);
            signal.activeSize = new DISPLAYCONFIG_2DREGION { cx = target.ActiveSize.Width, cy = target.ActiveSize.Height };
            signal.totalSize = new DISPLAYCONFIG_2DREGION { cx = target.TotalSize.Width, cy = target.TotalSize.Height };
            signal.videoStandard = target.VideoStandard;
            signal.scanLineOrdering = (DISPLAYCONFIG_SCANLINE_ORDERING)target.ScanLineOrdering;
        }
        else
        {
            throw new ArgumentException("El modo no es ni de source ni de target.", nameof(mode));
        }

        return native;
    }

    public static LUID ToNative(AdapterId id) => new() { LowPart = id.Low, HighPart = id.High };

    private static AdapterId ToModel(LUID id) => new(id.LowPart, id.HighPart);

    private static Rational ToModel(DISPLAYCONFIG_RATIONAL value) => new(value.Numerator, value.Denominator);

    private static DISPLAYCONFIG_RATIONAL ToNative(Rational value) =>
        new() { Numerator = value.Numerator, Denominator = value.Denominator };
}
