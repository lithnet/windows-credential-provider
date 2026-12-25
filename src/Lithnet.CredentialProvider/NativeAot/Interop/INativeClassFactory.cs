using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.Interop
{
    [GeneratedComInterface]
    [Guid("00000001-0000-0000-C000-000000000046")]
    internal partial interface INativeClassFactory
    {
        [PreserveSig]
        int CreateInstance(IntPtr outerUnknown, ref Guid interfaceId, out IntPtr instance);

        [PreserveSig]
        int LockServer([MarshalAs(UnmanagedType.Bool)] bool lockServer);
    }
}