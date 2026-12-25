using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    internal delegate int GetSerializationDelegate(IntPtr instance, out int response, out NativeCredentialSerialization serialization, out IntPtr statusText, out int statusIcon);
}