using System;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal unsafe class NativeCredentialEvents2Bridge : NativeCredentialEventsBridge, ICredentialProviderCredentialEvents2
    {
        internal NativeCredentialEvents2Bridge(IntPtr events, ICredentialTileAdapter credentialAdapter)
            : base(events, credentialAdapter)
        {
        }

        public int BeginFieldUpdates()
        {
            int resolveResult = this.Resolve(out IntPtr events2);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            void** vtable = *(void***)events2;
            delegate* unmanaged[Stdcall]<IntPtr, int> method = (delegate* unmanaged[Stdcall]<IntPtr, int>)vtable[13];
            return method(events2);
        }

        public int EndFieldUpdates()
        {
            int resolveResult = this.Resolve(out IntPtr events2);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            void** vtable = *(void***)events2;
            delegate* unmanaged[Stdcall]<IntPtr, int> method = (delegate* unmanaged[Stdcall]<IntPtr, int>)vtable[14];
            return method(events2);
        }

        public int SetFieldOptions(ICredentialProviderCredential credential, uint fieldId, FieldOptions options)
        {
            int resolveResult = this.Resolve(out IntPtr events2);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            IntPtr nativeCredential = IntPtr.Zero;

            try
            {
                int credentialResult = this.ResolveCredential(out nativeCredential);
                if (credentialResult != HRESULT.S_OK)
                {
                    return credentialResult;
                }

                void** vtable = *(void***)events2;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, FieldOptions, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, FieldOptions, int>)vtable[15];
                return method(events2, nativeCredential, fieldId, options);
            }
            finally
            {
                if (nativeCredential != IntPtr.Zero)
                {
                    ComPointer.Release(nativeCredential);
                }
            }
        }
    }
}
