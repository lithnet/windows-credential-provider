using System;
using System.Runtime.InteropServices.Marshalling;
using Lithnet.CredentialProvider.Interop;
using Lithnet.CredentialProvider.NativeAot.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    [GeneratedComClass]
    internal sealed unsafe partial class CredentialProviderClassFactory : INativeClassFactory
    {
        private const int ClassENoAggregation = unchecked((int)0x80040110);
        private readonly Func<CredentialProviderBase> providerFactory;

        internal CredentialProviderClassFactory(Func<CredentialProviderBase> providerFactory)
        {
            this.providerFactory = providerFactory ?? throw new ArgumentNullException(nameof(providerFactory));
        }

        public int CreateInstance(IntPtr outerUnknown, ref Guid interfaceId, out IntPtr instance)
        {
            instance = IntPtr.Zero;

            if (outerUnknown != IntPtr.Zero)
            {
                return ClassENoAggregation;
            }

            try
            {
                var provider = this.providerFactory();
                var adapter = new CredentialProviderAdapter(provider);
                instance = adapter.GetInterface(interfaceId);
                return instance == IntPtr.Zero ? HRESULT.E_NOINTERFACE : HRESULT.S_OK;
            }
            catch
            {
                instance = IntPtr.Zero;
                return HRESULT.E_FAIL;
            }
        }

        public int LockServer(bool lockServer)
        {
            return HRESULT.S_OK;
        }

        internal IntPtr GetInterface(Guid interfaceId)
        {
            IntPtr initial = (IntPtr)ComInterfaceMarshaller<INativeClassFactory>.ConvertToUnmanaged(this);

            try
            {
                int hresult = ComPointer.QueryInterface(initial, ref interfaceId, out IntPtr result);
                return hresult == HRESULT.S_OK ? result : IntPtr.Zero;
            }
            finally
            {
                ComPointer.Release(initial);
            }
        }
    }
}