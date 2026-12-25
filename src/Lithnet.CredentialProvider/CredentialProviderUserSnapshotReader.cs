using System;
using System.Collections.Generic;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider
{
    internal sealed class CredentialProviderUserSnapshotReader
    {
        private readonly ICredentialProviderLogger logger;

        internal CredentialProviderUserSnapshotReader(ICredentialProviderLoggerFactory loggerFactory)
        {
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            this.logger = loggerFactory.CreateLogger<CredentialProviderUserSnapshotReader>();
        }

        internal int Read(ICredentialProviderUserArray userArray, out IReadOnlyList<CredentialProviderUser> users)
        {
            var snapshots = new List<CredentialProviderUser>();
            users = snapshots.AsReadOnly();

            if (userArray == null)
            {
                return HRESULT.E_POINTER;
            }

            int countResult = userArray.GetCount(out uint count);
            if (countResult != HRESULT.S_OK)
            {
                this.logger.LogError($"ICredentialProviderUserArray.GetCount failed with HRESULT 0x{countResult:X8}");
                return HRESULT.S_FALSE;
            }

            for (uint index = 0; index < count; index++)
            {
                int getAtResult = userArray.GetAt(index, out ICredentialProviderUser user);
                if (getAtResult != HRESULT.S_OK || user == null)
                {
                    this.logger.LogError($"Could not get user at index {index}. HRESULT 0x{getAtResult:X8}");
                    continue;
                }

                snapshots.Add(this.ReadUser(user));
            }

            users = snapshots.AsReadOnly();
            return HRESULT.S_OK;
        }

        private CredentialProviderUser ReadUser(ICredentialProviderUser user)
        {
            string directSid = this.ReadSid(user);
            string qualifiedUserName = this.ReadString(user, PropertyKeys.PKEY_Identity_QualifiedUserName);
            string sid = this.ReadString(user, PropertyKeys.PKEY_Identity_PrimarySid);
            string userName = this.ReadString(user, PropertyKeys.PKEY_Identity_UserName);
            string displayName = this.ReadString(user, PropertyKeys.PKEY_Identity_DisplayName);
            string logonStatus = this.ReadString(user, PropertyKeys.PKEY_Identity_LogonStatusString);
            string providerId = this.ReadString(user, PropertyKeys.PKEY_Identity_ProviderID);

            return new CredentialProviderUser(
                directSid,
                qualifiedUserName,
                sid,
                userName,
                displayName,
                logonStatus,
                providerId);
        }

        private string ReadSid(ICredentialProviderUser user)
        {
            try
            {
                int hresult = user.GetSid(out string value);
                if (hresult != HRESULT.S_OK)
                {
                    this.logger.LogError($"ICredentialProviderUser.GetSid failed with HRESULT 0x{hresult:X8}");
                    return null;
                }

                return value;
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "ICredentialProviderUser.GetSid failed");
                return null;
            }
        }

        private string ReadString(ICredentialProviderUser user, PropertyKey propertyKey)
        {
            try
            {
                PropertyKey localPropertyKey = propertyKey;
                int hresult = user.GetStringValue(ref localPropertyKey, out string value);
                if (hresult != HRESULT.S_OK)
                {
                    this.logger.LogError($"ICredentialProviderUser.GetStringValue failed for property {propertyKey.FormatID} with HRESULT 0x{hresult:X8}");
                    return null;
                }

                return value;
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, $"ICredentialProviderUser.GetStringValue failed for property {propertyKey.FormatID}");
                return null;
            }
        }
    }
}
