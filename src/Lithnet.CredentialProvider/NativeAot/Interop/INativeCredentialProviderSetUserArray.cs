using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.Interop
{
    [GeneratedComInterface]
    [Guid("095C1484-1C0C-4388-9C6D-500E61BF84BD")]
    internal partial interface INativeCredentialProviderSetUserArray
    {
        [PreserveSig]
        int SetUserArray(IntPtr users);
    }
}