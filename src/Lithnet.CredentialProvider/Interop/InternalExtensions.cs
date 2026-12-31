using System;
using System.Diagnostics;
using System.Security;

namespace Lithnet.CredentialProvider.Interop
{
    internal static class InternalExtensions
    {
        [Conditional("DEBUG")]
        internal static void LogWarningDebug(this ICredentialProviderLogger logger, string message)
        {
            logger.LogWarning(message);
        }

        /// <summary>
        /// The maximum number of characters, excluding the null terminator, accepted from a caller-supplied string.
        /// </summary>
        internal const int MaxStringLength = 32767;

        internal static unsafe int Wcslen(this IntPtr addr)
        {
            if (addr == IntPtr.Zero)
            {
                return 0;
            }

            var c = (char*)(addr);

            for (int i = 0; i <= MaxStringLength; i++)
            {
                if (c[i] == '\0')
                {
                    return i;
                }
            }

            throw new ArgumentException($"The string is not null-terminated within {MaxStringLength} characters");
        }

        internal static unsafe string PtrToStringUniBounded(this IntPtr psz)
        {
            if (psz == IntPtr.Zero)
            {
                return string.Empty;
            }

            var length = psz.Wcslen();
            return new string((char*)psz, 0, length);
        }

        internal static unsafe SecureString IntPtrToSecureString(this IntPtr psz)
        {
            if (psz == IntPtr.Zero)
            {
                return new SecureString();
            }

            var length = psz.Wcslen();
            var charArray = (char*)psz;
            return new SecureString(charArray, length);
        }

        internal static string GetUserName(this ICredentialProviderUser user)
        {
            user.GetStringValue(PropertyKeys.PKEY_Identity_UserName, out var value);
            return value;
        }

        internal static string GetQualifiedUserName(this ICredentialProviderUser user)
        {
            user.GetStringValue(PropertyKeys.PKEY_Identity_QualifiedUserName, out var value);
            return value;
        }

        internal static string GetDisplayName(this ICredentialProviderUser user)
        {
            user.GetStringValue(PropertyKeys.PKEY_Identity_DisplayName, out var value);
            return value;
        }

        internal static string GetLogonStatus(this ICredentialProviderUser user)
        {
            user.GetStringValue(PropertyKeys.PKEY_Identity_LogonStatusString, out var value);
            return value;
        }

        internal static string GetPrimarySid(this ICredentialProviderUser user)
        {
            user.GetStringValue(PropertyKeys.PKEY_Identity_PrimarySid, out var value);
            return value;
        }

        internal static string GetProviderID(this ICredentialProviderUser user)
        {
            user.GetStringValue(PropertyKeys.PKEY_Identity_ProviderID, out var value);
            return value;
        }
    }
}
