using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct NativeFieldDescriptor
    {
        public uint FieldId;

        public int FieldType;

        public IntPtr Label;

        public Guid FieldTypeGuid;
    }
}