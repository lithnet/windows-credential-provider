using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct NativeTestPropertyKey
    {
        public Guid FormatId;

        public uint PropertyId;
    }
}
