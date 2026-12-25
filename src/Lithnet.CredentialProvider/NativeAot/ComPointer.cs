using System;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal static unsafe class ComPointer
    {
        internal static int QueryInterface(IntPtr instance, ref Guid interfaceId, out IntPtr result)
        {
            result = IntPtr.Zero;

            if (instance == IntPtr.Zero)
            {
                return HRESULT.E_POINTER;
            }

            void** vtable = *(void***)instance;
            delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int> queryInterface = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)vtable[0];
            Guid localInterfaceId = interfaceId;
            IntPtr localResult = IntPtr.Zero;
            int hresult = queryInterface(instance, &localInterfaceId, &localResult);
            result = localResult;
            return hresult;
        }

        internal static uint Release(IntPtr instance)
        {
            if (instance == IntPtr.Zero)
            {
                return 0;
            }

            void** vtable = *(void***)instance;
            delegate* unmanaged[Stdcall]<IntPtr, uint> release = (delegate* unmanaged[Stdcall]<IntPtr, uint>)vtable[2];
            return release(instance);
        }
    }
}