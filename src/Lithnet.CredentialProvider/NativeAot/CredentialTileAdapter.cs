using System;
using System.Runtime.InteropServices.Marshalling;
using Lithnet.CredentialProvider.NativeAot.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    [GeneratedComClass]
    internal sealed unsafe partial class CredentialTileAdapter : CredentialTileAdapterBase, INativeCredentialProviderCredential, INativeCredentialProviderCredentialWithFieldOptions, ICredentialTileAdapter
    {
        internal CredentialTileAdapter(CredentialTile tile)
            : base(tile)
        {
            this.SetCredentialAdapter(this);
        }

        public IntPtr GetInterface(Guid interfaceId)
        {
            IntPtr initial = (IntPtr)ComInterfaceMarshaller<INativeCredentialProviderCredential>.ConvertToUnmanaged(this);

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