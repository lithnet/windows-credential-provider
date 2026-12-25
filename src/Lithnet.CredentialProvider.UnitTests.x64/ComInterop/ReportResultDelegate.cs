using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    internal delegate int ReportResultDelegate(IntPtr instance, int status, int substatus, out IntPtr statusText, out int statusIcon);
}