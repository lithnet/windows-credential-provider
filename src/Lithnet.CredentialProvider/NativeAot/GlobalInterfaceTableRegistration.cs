using System;
using Lithnet.CredentialProvider.Interop;
using Lithnet.CredentialProvider.NativeAot.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal sealed unsafe class GlobalInterfaceTableRegistration : IDisposable
    {
        private readonly object syncRoot = new object();
        private readonly Guid interfaceId;
        private IntPtr globalInterfaceTable;
        private uint cookie;
        private bool isClosed;

        private GlobalInterfaceTableRegistration(Guid interfaceId, IntPtr globalInterfaceTable, uint cookie)
        {
            this.interfaceId = interfaceId;
            this.globalInterfaceTable = globalInterfaceTable;
            this.cookie = cookie;
        }

        internal static int Create(IntPtr sourceUnknown, Guid interfaceId, out GlobalInterfaceTableRegistration registration)
        {
            registration = null;

            if (sourceUnknown == IntPtr.Zero)
            {
                return HRESULT.E_POINTER;
            }

            int queryResult = ComPointer.QueryInterface(sourceUnknown, ref interfaceId, out IntPtr sourceInterface);
            if (queryResult != HRESULT.S_OK)
            {
                return queryResult;
            }

            IntPtr globalInterfaceTable = IntPtr.Zero;
            uint cookie = 0;

            try
            {
                int createResult = NativeComMethods.CreateGlobalInterfaceTable(out globalInterfaceTable);
                if (createResult != HRESULT.S_OK)
                {
                    return createResult;
                }

                int registerResult = RegisterInterface(globalInterfaceTable, sourceInterface, ref interfaceId, out cookie);
                if (registerResult != HRESULT.S_OK)
                {
                    return registerResult;
                }

                registration = new GlobalInterfaceTableRegistration(interfaceId, globalInterfaceTable, cookie);
                globalInterfaceTable = IntPtr.Zero;
                cookie = 0;
                return HRESULT.S_OK;
            }
            finally
            {
                if (cookie != 0 && globalInterfaceTable != IntPtr.Zero)
                {
                    RevokeInterface(globalInterfaceTable, cookie);
                }

                if (globalInterfaceTable != IntPtr.Zero)
                {
                    ComPointer.Release(globalInterfaceTable);
                }

                if (sourceInterface != IntPtr.Zero)
                {
                    ComPointer.Release(sourceInterface);
                }
            }
        }

        internal int Resolve(out IntPtr resolvedInterface)
        {
            lock (this.syncRoot)
            {
                resolvedInterface = IntPtr.Zero;

                if (this.isClosed)
                {
                    return HRESULT.E_FAIL;
                }

                Guid localInterfaceId = this.interfaceId;
                return GetInterface(this.globalInterfaceTable, this.cookie, ref localInterfaceId, out resolvedInterface);
            }
        }

        public void Dispose()
        {
            lock (this.syncRoot)
            {
                if (this.isClosed)
                {
                    return;
                }

                this.isClosed = true;

                if (this.cookie != 0)
                {
                    RevokeInterface(this.globalInterfaceTable, this.cookie);
                    this.cookie = 0;
                }

                if (this.globalInterfaceTable != IntPtr.Zero)
                {
                    ComPointer.Release(this.globalInterfaceTable);
                    this.globalInterfaceTable = IntPtr.Zero;
                }
            }
        }

        private static int RegisterInterface(IntPtr globalInterfaceTable, IntPtr sourceInterface, ref Guid interfaceId, out uint cookie)
        {
            void** vtable = *(void***)globalInterfaceTable;
            delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, uint*, int> register = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, uint*, int>)vtable[3];
            Guid localInterfaceId = interfaceId;
            uint localCookie = 0;
            int hresult = register(globalInterfaceTable, sourceInterface, &localInterfaceId, &localCookie);
            cookie = localCookie;
            return hresult;
        }

        private static int RevokeInterface(IntPtr globalInterfaceTable, uint cookie)
        {
            void** vtable = *(void***)globalInterfaceTable;
            delegate* unmanaged[Stdcall]<IntPtr, uint, int> revoke = (delegate* unmanaged[Stdcall]<IntPtr, uint, int>)vtable[4];
            return revoke(globalInterfaceTable, cookie);
        }

        private static int GetInterface(IntPtr globalInterfaceTable, uint cookie, ref Guid interfaceId, out IntPtr resolvedInterface)
        {
            void** vtable = *(void***)globalInterfaceTable;
            delegate* unmanaged[Stdcall]<IntPtr, uint, Guid*, IntPtr*, int> getInterface = (delegate* unmanaged[Stdcall]<IntPtr, uint, Guid*, IntPtr*, int>)vtable[5];
            Guid localInterfaceId = interfaceId;
            IntPtr localInterface = IntPtr.Zero;
            int hresult = getInterface(globalInterfaceTable, cookie, &localInterfaceId, &localInterface);
            resolvedInterface = localInterface;
            return hresult;
        }
    }
}