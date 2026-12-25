using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    internal delegate int GetComboBoxValueCountDelegate(IntPtr instance, uint fieldId, out uint itemCount, out uint selectedItem);
}