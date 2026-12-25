using System;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal interface ICredentialTileAdapter
    {
        IntPtr GetInterface(Guid interfaceId);
    }
}