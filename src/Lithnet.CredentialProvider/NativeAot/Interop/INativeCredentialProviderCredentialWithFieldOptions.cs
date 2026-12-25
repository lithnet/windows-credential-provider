using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.Interop
{
    [GeneratedComInterface]
    [Guid("DBC6FB30-C843-49E3-A645-573E6F39446A")]
    internal partial interface INativeCredentialProviderCredentialWithFieldOptions
    {
        [PreserveSig]
        int GetFieldOptions(uint fieldId, out FieldOptions options);
    }
}