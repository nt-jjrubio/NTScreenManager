using System.ComponentModel;

namespace NTScreenManager.Core.Displays;

public sealed class DisplayApiException(string function, int errorCode)
    : Exception($"{function} ha fallado con el error {errorCode}: {new Win32Exception(errorCode).Message}")
{
    public int ErrorCode { get; } = errorCode;
}
