using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct NativeCredentialSerialization
    {
        public uint AuthenticationPackage;

        public Guid ProviderClassGuid;

        public uint SerializationSize;

        public IntPtr SerializationData;
    }
}