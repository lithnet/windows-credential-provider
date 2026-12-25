using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    internal delegate int GetBitmapBufferValueDelegate(IntPtr instance, uint fieldId, out uint bufferSize, out IntPtr buffer);
}