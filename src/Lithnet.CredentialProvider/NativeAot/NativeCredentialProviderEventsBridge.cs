using System;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal sealed unsafe class NativeCredentialProviderEventsBridge : ICredentialProviderEvents, IDisposable
    {
        private static readonly Guid EventsInterfaceId = new Guid("34201E5A-A787-41A3-A5A4-BD6DCF2A854E");
        private readonly GlobalInterfaceTableRegistration registration;

        private NativeCredentialProviderEventsBridge(GlobalInterfaceTableRegistration registration)
        {
            this.registration = registration;
        }

        internal static int Create(IntPtr events, out NativeCredentialProviderEventsBridge bridge)
        {
            bridge = null;
            int hresult = GlobalInterfaceTableRegistration.Create(events, EventsInterfaceId, out GlobalInterfaceTableRegistration registration);

            if (hresult == HRESULT.S_OK)
            {
                bridge = new NativeCredentialProviderEventsBridge(registration);
            }

            return hresult;
        }

        public int CredentialsChanged(IntPtr adviseContext)
        {
            int resolveResult = this.registration.Resolve(out IntPtr events);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            try
            {
                void** vtable = *(void***)events;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int> credentialsChanged = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)vtable[3];
                return credentialsChanged(events, adviseContext);
            }
            finally
            {
                ComPointer.Release(events);
            }
        }

        public void Dispose()
        {
            this.registration.Dispose();
        }
    }
}