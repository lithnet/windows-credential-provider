using System;

namespace Lithnet.CredentialProvider.NativeAot.Interop
{
    internal static unsafe class NativeComMethods
    {
        private static readonly Guid GlobalInterfaceTableClassId = new Guid("00000323-0000-0000-C000-000000000046");
        private static readonly Guid GlobalInterfaceTableInterfaceId = new Guid("00000146-0000-0000-C000-000000000046");

        internal static int CreateGlobalInterfaceTable(out IntPtr globalInterfaceTable)
        {
            globalInterfaceTable = IntPtr.Zero;
            void* instance;
            int hresult = Windows.Win32.NativeComPInvoke.CoCreateInstance(
                in GlobalInterfaceTableClassId,
                null,
                Windows.Win32.System.Com.CLSCTX.CLSCTX_INPROC_SERVER,
                in GlobalInterfaceTableInterfaceId,
                out instance);

            globalInterfaceTable = (IntPtr)instance;
            return hresult;
        }
    }
}