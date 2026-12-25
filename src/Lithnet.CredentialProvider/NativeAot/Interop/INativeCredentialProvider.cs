using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.Interop
{
    [GeneratedComInterface]
    [Guid("D27C3481-5A1C-45B2-8AAA-C20EBBE8229E")]
    internal partial interface INativeCredentialProvider
    {
        [PreserveSig]
        int SetUsageScenario(UsageScenario usageScenario, CredUIWinFlags flags);

        [PreserveSig]
        int SetSerialization(ref CredentialSerialization serialization);

        [PreserveSig]
        int Advise(IntPtr events, IntPtr adviseContext);

        [PreserveSig]
        int UnAdvise();

        [PreserveSig]
        int GetFieldDescriptorCount(out uint count);

        [PreserveSig]
        int GetFieldDescriptorAt(uint index, out IntPtr descriptor);

        [PreserveSig]
        int GetCredentialCount(out uint count, out uint defaultCredential, out int autoLogonWithDefault);

        [PreserveSig]
        int GetCredentialAt(uint index, out IntPtr credential);
    }
}