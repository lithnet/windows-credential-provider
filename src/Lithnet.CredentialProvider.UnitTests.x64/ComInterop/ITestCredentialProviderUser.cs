using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [ComVisible(true)]
    [Guid("13793285-3EA6-40FD-B420-15F47DA41FBB")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ITestCredentialProviderUser
    {
        [PreserveSig]
        [return: MarshalAs(UnmanagedType.Error)]
        int GetSid(out IntPtr sid);

        [PreserveSig]
        [return: MarshalAs(UnmanagedType.Error)]
        int GetProviderId(out Guid providerId);

        [PreserveSig]
        [return: MarshalAs(UnmanagedType.Error)]
        int GetStringValue(ref NativeTestPropertyKey key, out IntPtr value);

        [PreserveSig]
        [return: MarshalAs(UnmanagedType.Error)]
        int GetValue(ref NativeTestPropertyKey key, IntPtr value);
    }
}
