#if NET8_0_OR_GREATER
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [GeneratedComInterface]
    [Guid("13793285-3EA6-40FD-B420-15F47DA41FBB")]
    internal partial interface INativeTestCredentialProviderUser
    {
        [PreserveSig]
        int GetSid(out IntPtr sid);

        [PreserveSig]
        int GetProviderId(out Guid providerId);

        [PreserveSig]
        int GetStringValue(ref NativeTestPropertyKey key, out IntPtr value);

        [PreserveSig]
        int GetValue(ref NativeTestPropertyKey key, IntPtr value);
    }
}
#endif
