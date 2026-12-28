namespace NTScreenManager.Core.Profiles;

/// <summary>Operación rechazada. El mensaje está pensado para mostrarse al usuario.</summary>
public sealed class ProfileException(string message) : Exception(message);
