using System;
using System.Runtime.InteropServices.Marshalling;
using Lithnet.CredentialProvider.Interop;
using Lithnet.CredentialProvider.NativeAot.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    [GeneratedComClass]
    internal sealed unsafe partial class CredentialProviderAdapter : INativeCredentialProvider, INativeCredentialProviderSetUserArray
    {
        private readonly CredentialProviderBase provider;
        private readonly CredentialTileAdapterRegistry tileAdapters;

        internal CredentialProviderAdapter(CredentialProviderBase provider)
        {
            this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
            this.tileAdapters = new CredentialTileAdapterRegistry();
        }

        public int SetUsageScenario(UsageScenario usageScenario, CredUIWinFlags flags)
        {
            return ((ICredentialProvider)this.provider).SetUsageScenario(usageScenario, flags);
        }

        public int SetSerialization(ref CredentialSerialization serialization)
        {
            return ((ICredentialProvider)this.provider).SetSerialization(ref serialization);
        }

        public int Advise(IntPtr events, IntPtr adviseContext)
        {
            int hresult = NativeCredentialProviderEventsBridge.Create(events, out NativeCredentialProviderEventsBridge bridge);
            if (hresult != HRESULT.S_OK)
            {
                return hresult;
            }

            hresult = this.provider.AdviseNative(bridge, bridge, adviseContext);
            if (hresult != HRESULT.S_OK)
            {
                bridge.Dispose();
            }

            return hresult;
        }

        public int UnAdvise()
        {
            return this.provider.UnAdviseNative();
        }

        public int GetFieldDescriptorCount(out uint count)
        {
            return ((ICredentialProvider)this.provider).GetFieldDescriptorCount(out count);
        }

        public int GetFieldDescriptorAt(uint index, out IntPtr descriptor)
        {
            return ((ICredentialProvider)this.provider).GetFieldDescriptorAt(index, out descriptor);
        }

        public int GetCredentialCount(out uint count, out uint defaultCredential, out int autoLogonWithDefault)
        {
            return ((ICredentialProvider)this.provider).GetCredentialCount(out count, out defaultCredential, out autoLogonWithDefault);
        }

        public int GetCredentialAt(uint index, out IntPtr credential)
        {
            credential = IntPtr.Zero;
            int hresult = ((ICredentialProvider)this.provider).GetCredentialAt(index, out ICredentialProviderCredential managedCredential);

            if (hresult != HRESULT.S_OK)
            {
                return hresult;
            }

            if (!(managedCredential is CredentialTile tile))
            {
                return HRESULT.E_NOINTERFACE;
            }

            ICredentialTileAdapter adapter = this.tileAdapters.GetOrCreate(tile);
            credential = adapter.GetInterface(typeof(INativeCredentialProviderCredential).GUID);
            return credential == IntPtr.Zero ? HRESULT.E_NOINTERFACE : HRESULT.S_OK;
        }

        public int SetUserArray(IntPtr users)
        {
            try
            {
                var reader = new NativeCredentialProviderUserSnapshotReader(this.provider.LoggerFactory);
                int hresult = reader.Read(users, out System.Collections.Generic.IReadOnlyList<CredentialProviderUser> snapshots);

                if (hresult != HRESULT.S_OK)
                {
                    return hresult;
                }

                this.provider.SetCredentialProviderUsers(snapshots);
                return HRESULT.S_OK;
            }
            catch
            {
                return HRESULT.E_FAIL;
            }
        }

        internal IntPtr GetInterface(Guid interfaceId)
        {
            IntPtr initial = (IntPtr)ComInterfaceMarshaller<INativeCredentialProvider>.ConvertToUnmanaged(this);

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
