using System;
using System.Runtime.InteropServices;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    internal sealed class TestCredentialProviderUser : ITestCredentialProviderUser, ICredentialProviderUser
    {
        internal TestCredentialProviderUser(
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
            this.ProviderId = providerId;
        }

        internal string DirectSid { get; set; }

        internal string DisplayName { get; set; }

        internal Guid? FailedPropertyFormatId { get; set; }

        internal int GetSidCallCount { get; private set; }

        internal int GetStringValueCallCount { get; private set; }

        internal string LogonStatus { get; set; }

        internal string ProviderId { get; set; }

        internal string QualifiedUserName { get; set; }

        internal string Sid { get; set; }

        internal string UserName { get; set; }

        public int GetSid(out IntPtr sid)
        {
            this.GetSidCallCount++;
            sid = this.DirectSid == null ? IntPtr.Zero : Marshal.StringToCoTaskMemUni(this.DirectSid);
            return CredentialProviderAbi.S_OK;
        }

        public int GetProviderId(out Guid providerId)
        {
            providerId = Guid.Empty;
            return CredentialProviderAbi.E_NOTIMPL;
        }

        public int GetStringValue(ref NativeTestPropertyKey key, out IntPtr value)
        {
            this.GetStringValueCallCount++;
            int hresult = this.GetStringValue(key.FormatId, out string stringValue);
            value = hresult == CredentialProviderAbi.S_OK && stringValue != null ? Marshal.StringToCoTaskMemUni(stringValue) : IntPtr.Zero;
            return hresult;
        }

        public int GetValue(ref NativeTestPropertyKey key, IntPtr value)
        {
            return CredentialProviderAbi.E_NOTIMPL;
        }

        int ICredentialProviderUser.GetSid(out string sid)
        {
            this.GetSidCallCount++;
            sid = this.DirectSid;
            return CredentialProviderAbi.S_OK;
        }

        int ICredentialProviderUser.GetProviderID(out Guid providerID)
        {
            providerID = Guid.Empty;
            return CredentialProviderAbi.E_NOTIMPL;
        }

        int ICredentialProviderUser.GetStringValue(ref PropertyKey key, out string stringValue)
        {
            this.GetStringValueCallCount++;
            return this.GetStringValue(key.FormatID, out stringValue);
        }

        int ICredentialProviderUser.GetValue(ref PropertyKey key, out PropertyValue value)
        {
            value = new PropertyValue();
            return CredentialProviderAbi.E_NOTIMPL;
        }

        private int GetStringValue(Guid formatId, out string stringValue)
        {
            stringValue = null;

            if (this.FailedPropertyFormatId.HasValue && this.FailedPropertyFormatId.Value == formatId)
            {
                return CredentialProviderAbi.E_FAIL;
            }

            if (formatId == PropertyKeys.PKEY_Identity_QualifiedUserName.FormatID)
            {
                stringValue = this.QualifiedUserName;
                return CredentialProviderAbi.S_OK;
            }

            if (formatId == PropertyKeys.PKEY_Identity_PrimarySid.FormatID)
            {
                stringValue = this.Sid;
                return CredentialProviderAbi.S_OK;
            }

            if (formatId == PropertyKeys.PKEY_Identity_UserName.FormatID)
            {
                stringValue = this.UserName;
                return CredentialProviderAbi.S_OK;
            }

            if (formatId == PropertyKeys.PKEY_Identity_DisplayName.FormatID)
            {
                stringValue = this.DisplayName;
                return CredentialProviderAbi.S_OK;
            }

            if (formatId == PropertyKeys.PKEY_Identity_LogonStatusString.FormatID)
            {
                stringValue = this.LogonStatus;
                return CredentialProviderAbi.S_OK;
            }

            if (formatId == PropertyKeys.PKEY_Identity_ProviderID.FormatID)
            {
                stringValue = this.ProviderId;
                return CredentialProviderAbi.S_OK;
            }

            return CredentialProviderAbi.E_INVALIDARG;
        }
    }
}
