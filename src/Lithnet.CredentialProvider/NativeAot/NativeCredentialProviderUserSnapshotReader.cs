using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal sealed unsafe class NativeCredentialProviderUserSnapshotReader
    {
        private readonly ICredentialProviderLogger logger;

        internal NativeCredentialProviderUserSnapshotReader(ICredentialProviderLoggerFactory loggerFactory)
        {
            if (loggerFactory == null)
            {
                throw new ArgumentNullException(nameof(loggerFactory));
            }

            this.logger = loggerFactory.CreateLogger<NativeCredentialProviderUserSnapshotReader>();
        }

        internal int Read(IntPtr userArray, out IReadOnlyList<CredentialProviderUser> users)
        {
            var snapshots = new List<CredentialProviderUser>();
            users = snapshots.AsReadOnly();

            if (userArray == IntPtr.Zero)
            {
                return HRESULT.E_POINTER;
            }

            int countResult = GetCount(userArray, out uint count);
            if (countResult != HRESULT.S_OK)
            {
                this.logger.LogError($"ICredentialProviderUserArray.GetCount failed with HRESULT 0x{countResult:X8}");
                return HRESULT.S_FALSE;
            }

            for (uint index = 0; index < count; index++)
            {
                int getAtResult = GetAt(userArray, index, out IntPtr user);
                if (getAtResult != HRESULT.S_OK || user == IntPtr.Zero)
                {
                    if (user != IntPtr.Zero)
                    {
                        ComPointer.Release(user);
                    }

                    this.logger.LogError($"Could not get user at index {index}. HRESULT 0x{getAtResult:X8}");
                    continue;
                }

                try
                {
                    snapshots.Add(this.ReadUser(user));
                }
                finally
                {
                    ComPointer.Release(user);
                }
            }

            users = snapshots.AsReadOnly();
            return HRESULT.S_OK;
        }

        private CredentialProviderUser ReadUser(IntPtr user)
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

        private string ReadSid(IntPtr user)
        {
            void** vtable = *(void***)user;
            delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int> getSid = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)vtable[3];
            IntPtr value = IntPtr.Zero;

            try
            {
                int hresult = getSid(user, &value);
                if (hresult != HRESULT.S_OK)
                {
                    this.logger.LogError($"ICredentialProviderUser.GetSid failed with HRESULT 0x{hresult:X8}");
                    return null;
                }

                return value == IntPtr.Zero ? null : Marshal.PtrToStringUni(value);
            }
            finally
            {
                if (value != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(value);
                }
            }
        }

        private string ReadString(IntPtr user, PropertyKey propertyKey)
        {
            void** vtable = *(void***)user;
            delegate* unmanaged[Stdcall]<IntPtr, PropertyKey*, IntPtr*, int> getStringValue = (delegate* unmanaged[Stdcall]<IntPtr, PropertyKey*, IntPtr*, int>)vtable[5];
            IntPtr value = IntPtr.Zero;
            PropertyKey localPropertyKey = propertyKey;

            try
            {
                int hresult = getStringValue(user, &localPropertyKey, &value);
                if (hresult != HRESULT.S_OK)
                {
                    this.logger.LogError($"ICredentialProviderUser.GetStringValue failed for property {propertyKey.FormatID} with HRESULT 0x{hresult:X8}");
                    return null;
                }

                return value == IntPtr.Zero ? null : Marshal.PtrToStringUni(value);
            }
            finally
            {
                if (value != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(value);
                }
            }
        }

        private static int GetCount(IntPtr userArray, out uint count)
        {
            void** vtable = *(void***)userArray;
            delegate* unmanaged[Stdcall]<IntPtr, uint*, int> getCount = (delegate* unmanaged[Stdcall]<IntPtr, uint*, int>)vtable[5];
            uint localCount = 0;
            int hresult = getCount(userArray, &localCount);
            count = localCount;
            return hresult;
        }

        private static int GetAt(IntPtr userArray, uint index, out IntPtr user)
        {
            void** vtable = *(void***)userArray;
            delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int> getAt = (delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)vtable[6];
            IntPtr localUser = IntPtr.Zero;
            int hresult = getAt(userArray, index, &localUser);
            user = localUser;
            return hresult;
        }
    }
}
