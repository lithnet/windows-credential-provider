using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [ComVisible(true)]
    [ClassInterface(ClassInterfaceType.None)]
    // The in-process call also requires the callback to implement the parameter's managed interface type.
    // ITestCredentialProviderUserArray keeps the COM contract under test independent of that adapter.
    internal sealed class TestCredentialProviderUserArray : ITestCredentialProviderUserArray, ICredentialProviderUserArray
    {
        private readonly List<TestCredentialProviderUser> users;

        internal TestCredentialProviderUserArray(params TestCredentialProviderUser[] users)
        {
            this.users = new List<TestCredentialProviderUser>(users ?? new TestCredentialProviderUser[0]);
        }

        public int GetAtCallCount { get; private set; }

        internal int GetAtResult { get; set; } = CredentialProviderAbi.S_OK;

        public int GetCountCallCount { get; private set; }

        internal int GetCountResult { get; set; } = CredentialProviderAbi.S_OK;

        public int SetProviderFilter(ref Guid providerToFilterTo)
        {
            return CredentialProviderAbi.E_NOTIMPL;
        }

        public int GetAccountOptions(out int accountOptions)
        {
            accountOptions = 0;
            return CredentialProviderAbi.S_OK;
        }

        public int GetCount(out uint userCount)
        {
            this.GetCountCallCount++;
            userCount = this.GetCountResult == CredentialProviderAbi.S_OK ? (uint)this.users.Count : 0;
            return this.GetCountResult;
        }

        public int GetAt(uint userIndex, out IntPtr user)
        {
            this.GetAtCallCount++;
            user = IntPtr.Zero;

            if (this.GetAtResult != CredentialProviderAbi.S_OK)
            {
                return this.GetAtResult;
            }

            if (userIndex >= this.users.Count)
            {
                return CredentialProviderAbi.E_INVALIDARG;
            }

            user = Marshal.GetComInterfaceForObject(this.users[(int)userIndex], typeof(ITestCredentialProviderUser));
            return CredentialProviderAbi.S_OK;
        }

        int ICredentialProviderUserArray.GetAccountOptions(out AccountOptions accountOptions)
        {
            accountOptions = AccountOptions.None;
            return CredentialProviderAbi.S_OK;
        }

        int ICredentialProviderUserArray.GetAt(uint userIndex, out ICredentialProviderUser user)
        {
            this.GetAtCallCount++;
            user = null;

            if (this.GetAtResult != CredentialProviderAbi.S_OK)
            {
                return this.GetAtResult;
            }

            if (userIndex >= this.users.Count)
            {
                return CredentialProviderAbi.E_INVALIDARG;
            }

            user = this.users[(int)userIndex];
            return CredentialProviderAbi.S_OK;
        }
    }
}
