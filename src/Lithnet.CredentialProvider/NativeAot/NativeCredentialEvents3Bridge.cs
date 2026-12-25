using System;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal sealed unsafe class NativeCredentialEvents3Bridge : NativeCredentialEvents2Bridge, ICredentialProviderCredentialEvents3
    {
        internal NativeCredentialEvents3Bridge(IntPtr events, ICredentialTileAdapter credentialAdapter)
            : base(events, credentialAdapter)
        {
        }

        public int SetFieldBitmapBuffer(ICredentialProviderCredential credential, uint fieldId, uint imageBufferSize, IntPtr imageBuffer)
        {
            int resolveResult = this.Resolve(out IntPtr events3);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            int credentialResult = this.ResolveCredential(out IntPtr nativeCredential);
            if (credentialResult != HRESULT.S_OK)
            {
                return credentialResult;
            }

            try
            {
                void** vtable = *(void***)events3;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, IntPtr, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, IntPtr, int>)vtable[16];
                return method(events3, nativeCredential, fieldId, imageBufferSize, imageBuffer);
            }
            finally
            {
                ComPointer.Release(nativeCredential);
            }
        }
    }
}
