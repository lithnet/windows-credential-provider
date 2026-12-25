using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [GeneratedComInterface]
    [Guid("34201E5A-A787-41A3-A5A4-BD6DCF2A854E")]
    internal partial interface INativeCredentialProviderEvents
    {
        [PreserveSig]
        int CredentialsChanged(IntPtr adviseContext);
    }
}