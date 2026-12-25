using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [GeneratedComInterface]
    [Guid("13793285-3EA6-40FD-B420-15F47DA41FBB")]
    internal partial interface INativeCredentialProviderUser
    {
        [PreserveSig]
        int GetSid(out IntPtr sid);

        [PreserveSig]
        int GetProviderId(out Guid providerId);

        [PreserveSig]
        int GetStringValue(ref PropertyKey key, out IntPtr value);

        [PreserveSig]
        int GetValue(ref PropertyKey key, IntPtr value);
    }
}