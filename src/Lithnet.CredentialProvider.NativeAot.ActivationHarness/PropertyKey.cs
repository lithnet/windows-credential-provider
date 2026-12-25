using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct PropertyKey
    {
        public Guid FormatId;

        public uint PropertyId;
    }
}