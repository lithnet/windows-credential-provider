using System;
using System.Collections.Generic;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider
{
    public abstract partial class CredentialProviderBase : ICredentialProviderSetUserArray
    {
        int ICredentialProviderSetUserArray.SetUserArray(ICredentialProviderUserArray users)
        {
            try
            {
                this.logger.LogTrace("SetUserArray");

                var reader = new CredentialProviderUserSnapshotReader(this.LoggerFactory);
                int hresult = reader.Read(users, out IReadOnlyList<CredentialProviderUser> snapshots);
                if (hresult != HRESULT.S_OK)
                {
                    return hresult;
                }

                this.logger.LogTrace($"SetUserArray called with {snapshots.Count} users");
                this.SetCredentialProviderUsers(snapshots);
                return HRESULT.S_OK;
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "SetUserArray failed");
                return HRESULT.E_FAIL;
            }
        }
    }
}
