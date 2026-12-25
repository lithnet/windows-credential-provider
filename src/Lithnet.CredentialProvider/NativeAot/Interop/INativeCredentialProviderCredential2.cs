using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.Interop
{
    [GeneratedComInterface]
    [Guid("FD672C54-40EA-4D6E-9B49-CFB1A7507BD7")]
    internal partial interface INativeCredentialProviderCredential2 : INativeCredentialProviderCredential
    {
        [PreserveSig]
        int GetUserSid(out IntPtr sid);
    }
}