using System;
using System.Diagnostics.CodeAnalysis;

namespace Wpf.Ui.Violeta.Win32;

internal static partial class LParamHelper
{
    [SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public static int GET_X_LPARAM(IntPtr lParam)
    {
        return LOWORD(unchecked((int)lParam.ToInt64()));
    }

    [SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public static int GET_Y_LPARAM(IntPtr lParam)
    {
        return HIWORD(unchecked((int)lParam.ToInt64()));
    }

    [SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public static int HIWORD(int i)
    {
        return (short)(i >> 16);
    }

    [SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
    public static int LOWORD(int i)
    {
        return (short)(i & 0xFFFF);
    }
}
