using System;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [GeneratedComClass]
    internal sealed unsafe partial class CredentialProviderUserArrayCallback : INativeCredentialProviderUserArray
    {
        private const int EInvalidArgument = unchecked((int)0x80070057);
        private const int SOk = 0;
        private readonly CredentialProviderUserCallback user;

        internal CredentialProviderUserArrayCallback(CredentialProviderUserCallback user)
        {
            this.user = user ?? throw new ArgumentNullException(nameof(user));
        }

        internal int GetAtCallCount { get; private set; }

        internal int GetCountCallCount { get; private set; }

        public int SetProviderFilter(ref Guid providerId)
        {
            return SOk;
        }

        public int GetAccountOptions(out int accountOptions)
        {
            accountOptions = 0;
            return SOk;
        }

        public int GetCount(out uint count)
        {
            this.GetCountCallCount++;
            count = 1;
            return SOk;
        }

        public int GetAt(uint index, out IntPtr user)
        {
            this.GetAtCallCount++;
            user = IntPtr.Zero;

            if (index != 0)
            {
                return EInvalidArgument;
            }

            user = (IntPtr)ComInterfaceMarshaller<INativeCredentialProviderUser>.ConvertToUnmanaged(this.user);
            return SOk;
        }
    }
}