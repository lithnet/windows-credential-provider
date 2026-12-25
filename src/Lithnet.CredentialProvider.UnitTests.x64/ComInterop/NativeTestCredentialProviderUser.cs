#if NET8_0_OR_GREATER
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [GeneratedComClass]
    internal sealed partial class NativeTestCredentialProviderUser : INativeTestCredentialProviderUser
    {
        internal NativeTestCredentialProviderUser(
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
            value = IntPtr.Zero;

            if (this.FailedPropertyFormatId.HasValue && this.FailedPropertyFormatId.Value == key.FormatId)
            {
                return CredentialProviderAbi.E_FAIL;
            }

            string stringValue = this.GetStringValue(key.FormatId);
            if (stringValue == null)
            {
                return CredentialProviderAbi.S_OK;
            }

            value = Marshal.StringToCoTaskMemUni(stringValue);
            return CredentialProviderAbi.S_OK;
        }

        public int GetValue(ref NativeTestPropertyKey key, IntPtr value)
        {
            return CredentialProviderAbi.E_NOTIMPL;
        }

        private string GetStringValue(Guid formatId)
        {
            if (formatId == PropertyKeys.PKEY_Identity_QualifiedUserName.FormatID)
            {
                return this.QualifiedUserName;
            }

            if (formatId == PropertyKeys.PKEY_Identity_PrimarySid.FormatID)
            {
                return this.Sid;
            }

            if (formatId == PropertyKeys.PKEY_Identity_UserName.FormatID)
            {
                return this.UserName;
            }

            if (formatId == PropertyKeys.PKEY_Identity_DisplayName.FormatID)
            {
                return this.DisplayName;
            }

            if (formatId == PropertyKeys.PKEY_Identity_LogonStatusString.FormatID)
            {
                return this.LogonStatus;
            }

            if (formatId == PropertyKeys.PKEY_Identity_ProviderID.FormatID)
            {
                return this.ProviderId;
            }

            return null;
        }
    }
}
#endif
