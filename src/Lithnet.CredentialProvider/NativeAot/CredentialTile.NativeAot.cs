using System;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider
{
    public abstract partial class CredentialTile
    {
        private IDisposable nativeCredentialEvents;

        internal int AdviseNative(ICredentialProviderCredentialEvents credentialEvents, IDisposable eventsOwner)
        {
            try
            {
                this.logger.LogTrace("Advise");
                IDisposable oldEventsOwner = this.nativeCredentialEvents;
                this.Controls.AssignEvents(credentialEvents);
                this.events = credentialEvents;
                this.events2 = credentialEvents as ICredentialProviderCredentialEvents2;
                this.nativeCredentialEvents = eventsOwner;
                oldEventsOwner?.Dispose();
                this.OnLoad();
                return HRESULT.S_OK;
            }
            catch (Exception ex)
            {
                this.Controls.UnassignEvents();
                this.events2 = null;
                this.events = null;
                this.nativeCredentialEvents = null;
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
                IDisposable eventsOwner = this.nativeCredentialEvents;
                this.Controls.UnassignEvents();
                this.events2 = null;
                this.events = null;
                this.nativeCredentialEvents = null;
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