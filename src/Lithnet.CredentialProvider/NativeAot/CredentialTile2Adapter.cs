using System;
using System.Runtime.InteropServices.Marshalling;
using Lithnet.CredentialProvider.NativeAot.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    [GeneratedComClass]
    internal sealed unsafe partial class CredentialTile2Adapter : CredentialTileAdapterBase, INativeCredentialProviderCredential2, INativeCredentialProviderCredentialWithFieldOptions, ICredentialTileAdapter
    {
        internal CredentialTile2Adapter(CredentialTile2 tile)
            : base(tile)
        {
            this.SetCredentialAdapter(this);
        }

        public IntPtr GetInterface(Guid interfaceId)
        {
            IntPtr initial = (IntPtr)ComInterfaceMarshaller<INativeCredentialProviderCredential2>.ConvertToUnmanaged(this);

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