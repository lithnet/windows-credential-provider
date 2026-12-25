using System;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider
{
    public abstract partial class CredentialProviderBase
    {
        private IDisposable nativeCredentialProviderEvents;

        internal int AdviseNative(ICredentialProviderEvents events, IDisposable eventsOwner, IntPtr adviseContext)
        {
            try
            {
                this.logger.LogTrace($"Advise: {adviseContext}");
                IDisposable oldEventsOwner = this.nativeCredentialProviderEvents;
                this.credentialProviderEventsAdviseContext = adviseContext;
                this.CredentialProviderEvents = events;
                this.nativeCredentialProviderEvents = eventsOwner;
                oldEventsOwner?.Dispose();
                this.OnLoad();
                return HRESULT.S_OK;
            }
            catch (Exception ex)
            {
                this.CredentialProviderEvents = null;
                this.credentialProviderEventsAdviseContext = IntPtr.Zero;
                this.nativeCredentialProviderEvents = null;
                eventsOwner?.Dispose();
                this.logger.LogError(ex, "Advise failed");
                return HRESULT.E_FAIL;
            }
        }

        internal int UnAdviseNative()
        {
            try
            {
                this.logger.LogTrace("Unadvise");
                IDisposable eventsOwner = this.nativeCredentialProviderEvents;
                this.CredentialProviderEvents = null;
                this.credentialProviderEventsAdviseContext = IntPtr.Zero;
                this.nativeCredentialProviderEvents = null;
                eventsOwner?.Dispose();
                this.OnUnload();
                return HRESULT.S_OK;
            }
            catch (Exception ex)
            {
                this.logger.LogError(ex, "UnAdvise failed");
                return HRESULT.E_FAIL;
            }
        }
    }
}