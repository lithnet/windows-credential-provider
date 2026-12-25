using System;
using System.Runtime.InteropServices.Marshalling;
using Lithnet.CredentialProvider.NativeAot.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    [GeneratedComClass]
    internal sealed unsafe partial class CredentialTile3Adapter : CredentialTileAdapterBase, INativeCredentialProviderCredential3, INativeCredentialProviderCredentialWithFieldOptions, ICredentialTileAdapter
    {
        internal CredentialTile3Adapter(CredentialTile3 tile)
            : base(tile)
        {
            this.SetCredentialAdapter(this);
        }

        public IntPtr GetInterface(Guid interfaceId)
        {
            IntPtr initial = (IntPtr)ComInterfaceMarshaller<INativeCredentialProviderCredential3>.ConvertToUnmanaged(this);

            try
            {
                int hresult = ComPointer.QueryInterface(initial, ref interfaceId, out IntPtr result);
                return hresult == 0 ? result : IntPtr.Zero;
            }
            finally
            {
                ComPointer.Release(initial);
            }
        }
    }
}