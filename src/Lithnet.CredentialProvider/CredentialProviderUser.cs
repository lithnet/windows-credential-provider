using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider
{
    /// <summary>
    /// Represents a user provided by the credential framework.
    /// </summary>
    /// <remarks>The framework captures the values when Windows supplies the user list. The values in an instance do not change. A property is <see langword="null"/> if Windows does not supply that value. If Windows supplies a new user list, the framework creates new instances for that list.</remarks>
    public class CredentialProviderUser
    {
        internal CredentialProviderUser(
            string directSid,
            string qualifiedUserName,
            string sid,
            string userName,
            string displayName,
            string logonStatus,
            string providerId)
        {
            this.DirectSid = directSid;
            this.QualifiedUserName = qualifiedUserName;
            this.Sid = sid;
            this.UserName = userName;
            this.DisplayName = displayName;
            this.LogonStatus = logonStatus;
            this.ProviderID = providerId;
        }

        internal string DirectSid { get; }

        /// <summary>
        /// Gets the qualified username of the user. This name is used to pack an authentication buffer.
        /// </summary>
        public string QualifiedUserName { get; }

        /// <summary>
        /// Gets the SID of the user.
        /// </summary>
        public string Sid { get; }

        /// <summary>
        /// Gets the username of the user.
        /// </summary>
        public string UserName { get; }

        /// <summary>
        /// Gets the display name of the user.
        /// </summary>
        public string DisplayName { get; }

        /// <summary>
        /// Gets the logon status of the user. This value does not apply to the CredUI scenario.
        /// </summary>
        /// <remarks>For example, "Signed-in" or "Locked".</remarks>
        public string LogonStatus { get; }

        /// <summary>
        /// Gets the user's provider ID.
        /// </summary>
        public string ProviderID { get; }

        internal int GetSid(out string value)
        {
            value = this.DirectSid;
            return value == null ? HRESULT.E_FAIL : HRESULT.S_OK;
        }
    }
}
