using NTScreenManager.Core.Displays;

namespace NTScreenManager.Core.Profiles;

/// <summary>Un monitor dentro de un perfil. Se identifica por <see cref="DevicePath"/>.</summary>
/// <param name="Resolution">La de antes de girar, igual que <see cref="SourceMode.Resolution"/>.</param>
/// <param name="Refresh">Fracción exacta, sin redondear.</param>
public sealed record ProfileMonitor(
    string DevicePath,
    string FriendlyName,
    PixelPoint Position,
    PixelSize Resolution,
    Rational Refresh,
    DisplayRotation Rotation,
    DisplayPixelFormat PixelFormat,
    DisplayScaling Scaling,
    TargetMode TargetMode);

/// <param name="Confirmed">El usuario ya confirmó alguna vez esta disposición.</param>
public sealed record DisplayProfile(
    Guid Id,
    string Name,
    IReadOnlyList<ProfileMonitor> Monitors,
    bool Confirmed = false);
