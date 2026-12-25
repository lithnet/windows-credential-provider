#if NET8_0_OR_GREATER
using System;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [GeneratedComClass]
    internal sealed unsafe partial class NativeTestCredentialProviderUserArray : INativeTestCredentialProviderUserArray
    {
        private readonly NativeTestCredentialProviderUser user;

        internal NativeTestCredentialProviderUserArray(NativeTestCredentialProviderUser user)
        {
            this.user = user ?? throw new ArgumentNullException(nameof(user));
        }

        internal int GetAtCallCount { get; private set; }

        internal int GetAtResult { get; set; } = CredentialProviderAbi.S_OK;

        internal int GetCountCallCount { get; private set; }

        internal int GetCountResult { get; set; } = CredentialProviderAbi.S_OK;

        public int SetProviderFilter(ref Guid providerId)
        {
            return CredentialProviderAbi.E_NOTIMPL;
        }

        public int GetAccountOptions(out int accountOptions)
        {
            accountOptions = 0;
            return CredentialProviderAbi.S_OK;
        }

        public int GetCount(out uint count)
        {
            this.GetCountCallCount++;
            count = this.GetCountResult == CredentialProviderAbi.S_OK ? 1U : 0U;
            return this.GetCountResult;
        }

        public int GetAt(uint index, out IntPtr user)
        {
            this.GetAtCallCount++;
            user = IntPtr.Zero;

            if (this.GetAtResult != CredentialProviderAbi.S_OK)
            {
                return this.GetAtResult;
            }

            if (index != 0)
            {
                return CredentialProviderAbi.E_INVALIDARG;
            }

            user = (IntPtr)ComInterfaceMarshaller<INativeTestCredentialProviderUser>.ConvertToUnmanaged(this.user);
            return CredentialProviderAbi.S_OK;
        }
    }
}
#endif
