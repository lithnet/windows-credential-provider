#if NET8_0_OR_GREATER
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [GeneratedComInterface]
    [Guid("90C119AE-0F18-4520-A1F1-114366A40FE8")]
    internal partial interface INativeTestCredentialProviderUserArray
    {
        [PreserveSig]
        int SetProviderFilter(ref Guid providerId);

        [PreserveSig]
        int GetAccountOptions(out int accountOptions);

        [PreserveSig]
        int GetCount(out uint count);

        [PreserveSig]
        int GetAt(uint index, out IntPtr user);
    }
}
#endif
