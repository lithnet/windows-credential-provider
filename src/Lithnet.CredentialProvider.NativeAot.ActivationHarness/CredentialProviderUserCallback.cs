using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [GeneratedComClass]
    internal sealed partial class CredentialProviderUserCallback : INativeCredentialProviderUser
    {
        private const int ENotImplemented = unchecked((int)0x80004001);
        private const int SOk = 0;

        internal CredentialProviderUserCallback(string sid)
        {
            this.Sid = sid;
        }

        internal int GetSidCallCount { get; private set; }

        internal int GetStringValueCallCount { get; private set; }

        internal string Sid { get; }

        public int GetSid(out IntPtr sid)
        {
            this.GetSidCallCount++;
            sid = Marshal.StringToCoTaskMemUni(this.Sid);
            return SOk;
        }

        public int GetProviderId(out Guid providerId)
        {
            providerId = Guid.Empty;
            return ENotImplemented;
        }

        public int GetStringValue(ref PropertyKey key, out IntPtr value)
        {
            this.GetStringValueCallCount++;
            value = Marshal.StringToCoTaskMemUni($"property-{key.PropertyId}");
            return SOk;
        }

        public int GetValue(ref PropertyKey key, IntPtr value)
        {
            return ENotImplemented;
        }
    }
}