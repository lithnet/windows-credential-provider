using System;
using System.Runtime.InteropServices;
using System.Threading;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal unsafe class NativeCredentialEventsBridge : ICredentialProviderCredentialEvents, IDisposable
    {
        protected static readonly Guid Events2InterfaceId = new Guid("B53C00B6-9922-4B78-B1F4-DDFE774DC39B");
        protected static readonly Guid Events3InterfaceId = new Guid("2D8DEEB8-1322-4973-8DF9-B282F2468290");
        private static readonly Guid EventsInterfaceId = new Guid("FA6FA76B-66B7-4B11-95F1-86171118E816");
        private readonly ICredentialTileAdapter credentialAdapter;
        private IntPtr events;

        protected NativeCredentialEventsBridge(IntPtr events, ICredentialTileAdapter credentialAdapter)
        {
            this.events = events;
            this.credentialAdapter = credentialAdapter ?? throw new ArgumentNullException(nameof(credentialAdapter));
        }

        internal static int Create(IntPtr events, ICredentialTileAdapter credentialAdapter, out NativeCredentialEventsBridge bridge)
        {
            bridge = null;

            if (events == IntPtr.Zero)
            {
                return HRESULT.E_POINTER;
            }

            if (credentialAdapter == null)
            {
                return HRESULT.E_POINTER;
            }

            Guid events3InterfaceId = Events3InterfaceId;
            int hresult = ComPointer.QueryInterface(events, ref events3InterfaceId, out IntPtr events3);
            if (hresult == HRESULT.S_OK)
            {
                bridge = new NativeCredentialEvents3Bridge(events3, credentialAdapter);
                return HRESULT.S_OK;
            }

            if (hresult != HRESULT.E_NOINTERFACE)
            {
                return hresult;
            }

            Guid events2InterfaceId = Events2InterfaceId;
            hresult = ComPointer.QueryInterface(events, ref events2InterfaceId, out IntPtr events2);
            if (hresult == HRESULT.S_OK)
            {
                bridge = new NativeCredentialEvents2Bridge(events2, credentialAdapter);
                return HRESULT.S_OK;
            }

            if (hresult != HRESULT.E_NOINTERFACE)
            {
                return hresult;
            }

            Guid eventsInterfaceId = EventsInterfaceId;
            hresult = ComPointer.QueryInterface(events, ref eventsInterfaceId, out IntPtr events1);
            if (hresult == HRESULT.S_OK)
            {
                bridge = new NativeCredentialEventsBridge(events1, credentialAdapter);
            }

            return hresult;
        }

        public int SetFieldState(ICredentialProviderCredential credential, uint fieldId, FieldState fieldState)
        {
            int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            try
            {
                void** vtable = *(void***)events;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, FieldState, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, FieldState, int>)vtable[3];
                return method(events, nativeCredential, fieldId, fieldState);
            }
            finally
            {
                ReleaseCallContext(nativeCredential);
            }
        }

        public int SetFieldInteractiveState(ICredentialProviderCredential credential, uint fieldId, FieldInteractiveState fieldInteractiveState)
        {
            int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            try
            {
                void** vtable = *(void***)events;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, FieldInteractiveState, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, FieldInteractiveState, int>)vtable[4];
                return method(events, nativeCredential, fieldId, fieldInteractiveState);
            }
            finally
            {
                ReleaseCallContext(nativeCredential);
            }
        }

        public int SetFieldString(ICredentialProviderCredential credential, uint fieldId, IntPtr value)
        {
            int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            try
            {
                void** vtable = *(void***)events;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, int>)vtable[5];
                return method(events, nativeCredential, fieldId, value);
            }
            finally
            {
                ReleaseCallContext(nativeCredential);
            }
        }

        public int SetFieldCheckbox(ICredentialProviderCredential credential, uint fieldId, int isChecked, string label)
        {
            int allocationResult = NativeString.Allocate(label, out IntPtr nativeLabel);
            if (allocationResult != HRESULT.S_OK)
            {
                return allocationResult;
            }

            try
            {
                int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
                if (resolveResult != HRESULT.S_OK)
                {
                    return resolveResult;
                }

                try
                {
                    void** vtable = *(void***)events;
                    delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, int, IntPtr, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, int, IntPtr, int>)vtable[6];
                    return method(events, nativeCredential, fieldId, isChecked, nativeLabel);
                }
                finally
                {
                    ReleaseCallContext(nativeCredential);
                }
            }
            finally
            {
                if (nativeLabel != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(nativeLabel);
                }
            }
        }

        public int SetFieldBitmap(ICredentialProviderCredential credential, uint fieldId, IntPtr bitmap)
        {
            int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            try
            {
                void** vtable = *(void***)events;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, int>)vtable[7];
                return method(events, nativeCredential, fieldId, bitmap);
            }
            finally
            {
                ReleaseCallContext(nativeCredential);
            }
        }

        public int SetFieldComboBoxSelectedItem(ICredentialProviderCredential credential, uint fieldId, uint selectedItem)
        {
            int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            try
            {
                void** vtable = *(void***)events;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, int>)vtable[8];
                return method(events, nativeCredential, fieldId, selectedItem);
            }
            finally
            {
                ReleaseCallContext(nativeCredential);
            }
        }

        public int DeleteFieldComboBoxItem(ICredentialProviderCredential credential, uint fieldId, uint item)
        {
            int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            try
            {
                void** vtable = *(void***)events;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, int>)vtable[9];
                return method(events, nativeCredential, fieldId, item);
            }
            finally
            {
                ReleaseCallContext(nativeCredential);
            }
        }

        public int AppendFieldComboBoxItem(ICredentialProviderCredential credential, uint fieldId, string item)
        {
            int allocationResult = NativeString.Allocate(item, out IntPtr nativeItem);
            if (allocationResult != HRESULT.S_OK)
            {
                return allocationResult;
            }

            try
            {
                int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
                if (resolveResult != HRESULT.S_OK)
                {
                    return resolveResult;
                }

                try
                {
                    void** vtable = *(void***)events;
                    delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, IntPtr, int>)vtable[10];
                    return method(events, nativeCredential, fieldId, nativeItem);
                }
                finally
                {
                    ReleaseCallContext(nativeCredential);
                }
            }
            finally
            {
                if (nativeItem != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(nativeItem);
                }
            }
        }

        public int SetFieldSubmitButton(ICredentialProviderCredential credential, uint fieldId, uint adjacentTo)
        {
            int resolveResult = this.ResolveCallContext(out IntPtr events, out IntPtr nativeCredential);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            try
            {
                void** vtable = *(void***)events;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, uint, uint, int>)vtable[11];
                return method(events, nativeCredential, fieldId, adjacentTo);
            }
            finally
            {
                ReleaseCallContext(nativeCredential);
            }
        }

        public int OnCreatingWindow(out IntPtr ownerWindow)
        {
            ownerWindow = IntPtr.Zero;
            int resolveResult = this.Resolve(out IntPtr events);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            void** vtable = *(void***)events;
            delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int> method = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)vtable[12];
            IntPtr localOwnerWindow = IntPtr.Zero;
            int hresult = method(events, &localOwnerWindow);
            ownerWindow = localOwnerWindow;
            return hresult;
        }

        public void Dispose()
        {
            IntPtr events = Interlocked.Exchange(ref this.events, IntPtr.Zero);
            ComPointer.Release(events);
        }

        protected int Resolve(out IntPtr events)
        {
            events = this.events;
            return events == IntPtr.Zero ? HRESULT.E_FAIL : HRESULT.S_OK;
        }

        protected int ResolveCredential(out IntPtr credential)
        {
            credential = this.credentialAdapter.GetInterface(typeof(Interop.INativeCredentialProviderCredential).GUID);
            return credential == IntPtr.Zero ? HRESULT.E_NOINTERFACE : HRESULT.S_OK;
        }

        private int ResolveCallContext(out IntPtr events, out IntPtr credential)
        {
            credential = IntPtr.Zero;
            int resolveResult = this.Resolve(out events);
            if (resolveResult != HRESULT.S_OK)
            {
                return resolveResult;
            }

            int credentialResult = this.ResolveCredential(out credential);
            if (credentialResult != HRESULT.S_OK)
            {
                events = IntPtr.Zero;
                return credentialResult;
            }

            return HRESULT.S_OK;
        }

        private static void ReleaseCallContext(IntPtr credential)
        {
            ComPointer.Release(credential);
        }
    }
}
