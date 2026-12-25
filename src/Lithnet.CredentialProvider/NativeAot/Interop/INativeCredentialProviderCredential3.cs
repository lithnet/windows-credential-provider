using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.Interop
{
    [GeneratedComInterface]
    [Guid("64A5010E-4363-41F8-9738-19045C20DABC")]
    internal partial interface INativeCredentialProviderCredential3 : INativeCredentialProviderCredential2
    {
        [PreserveSig]
        int GetBitmapBufferValue(uint fieldId, out uint imageBufferSize, out IntPtr imageBuffer);
    }
}