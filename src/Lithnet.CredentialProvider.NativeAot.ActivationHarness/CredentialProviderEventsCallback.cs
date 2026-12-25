using System;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [GeneratedComClass]
    internal sealed partial class CredentialProviderEventsCallback : INativeCredentialProviderEvents
    {
        private const int SOk = 0;

        internal int CredentialsChangedCallCount { get; private set; }

        internal IntPtr LastAdviseContext { get; private set; }

        public int CredentialsChanged(IntPtr adviseContext)
        {
            this.CredentialsChangedCallCount++;
            this.LastAdviseContext = adviseContext;
            return SOk;
        }
    }
}