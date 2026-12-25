using System;

namespace Lithnet.CredentialProvider.Interop
{
    internal sealed class CredentialEvents : IDisposable
    {
        private readonly ICredentialProviderCredential credential;
        private readonly ICredentialProviderCredentialEvents events;
        private readonly ICredentialProviderCredentialEvents2 events2;
        private readonly CredentialEventDispatcher dispatcher;
        private readonly bool useEvents3;
        private ICredentialProviderCredentialEvents3 events3;
        private bool events3QueryCompleted;

        internal CredentialEvents(
            ICredentialProviderCredential credential,
            ICredentialProviderCredentialEvents events,
            bool useEvents3,
            ICredentialProviderLogger logger)
        {
            this.credential = credential ?? throw new ArgumentNullException(nameof(credential));
            this.events = events ?? throw new ArgumentNullException(nameof(events));
            this.events2 = events as ICredentialProviderCredentialEvents2;
            this.useEvents3 = useEvents3;
            this.dispatcher = new CredentialEventDispatcher(logger);
        }

        internal bool SupportsEvents2 => this.events2 != null;

        internal bool SupportsEvents3
        {
            get
            {
                if (!this.useEvents3)
                {
                    return false;
                }

                this.dispatcher.Invoke(this.EnsureEvents3QueryCompleted);
                return this.events3 != null;
            }
        }

        public void Dispose()
        {
            this.dispatcher.Dispose();
        }

        internal void AppendFieldComboBoxItem(uint fieldId, string item)
        {
            this.dispatcher.Invoke(() => this.events.AppendFieldComboBoxItem(this.credential, fieldId, item));
        }

        internal void BeginFieldUpdates()
        {
            this.dispatcher.Invoke(() => this.events2.BeginFieldUpdates());
        }

        internal IntPtr CreateParentWindowHwnd()
        {
            int result = HRESULT.E_FAIL;
            IntPtr ownerWindow = IntPtr.Zero;

            this.dispatcher.Invoke(() => result = this.events.OnCreatingWindow(out ownerWindow));

            if (result != HRESULT.S_OK)
            {
                throw new System.Runtime.InteropServices.COMException("Unable to obtain parent window handle", result);
            }

            return ownerWindow;
        }

        internal void DeleteFieldComboBoxItem(uint fieldId, uint item)
        {
            this.dispatcher.Invoke(() => this.events.DeleteFieldComboBoxItem(this.credential, fieldId, item));
        }

        internal void EndFieldUpdates()
        {
            this.dispatcher.Invoke(() => this.events2.EndFieldUpdates());
        }

        internal void SetFieldBitmap(uint fieldId, IntPtr bitmap)
        {
            this.dispatcher.Invoke(() => this.events2.SetFieldBitmap(this.credential, fieldId, bitmap));
        }

        internal void SetFieldBitmapBuffer(uint fieldId, uint imageBufferSize, IntPtr imageBuffer)
        {
            this.dispatcher.Invoke(() => this.events3.SetFieldBitmapBuffer(this.credential, fieldId, imageBufferSize, imageBuffer));
        }

        internal void SetFieldCheckbox(uint fieldId, int isChecked, string label)
        {
            this.dispatcher.Invoke(() => this.events.SetFieldCheckbox(this.credential, fieldId, isChecked, label));
        }

        internal void SetFieldComboBoxSelectedItem(uint fieldId, uint selectedItem)
        {
            this.dispatcher.Invoke(() => this.events.SetFieldComboBoxSelectedItem(this.credential, fieldId, selectedItem));
        }

        internal void SetFieldInteractiveState(uint fieldId, FieldInteractiveState state)
        {
            this.dispatcher.Invoke(() => this.events.SetFieldInteractiveState(this.credential, fieldId, state));
        }

        internal void SetFieldOptions(uint fieldId, FieldOptions options)
        {
            if (this.events2 != null)
            {
                this.dispatcher.Invoke(() => this.events2.SetFieldOptions(this.credential, fieldId, options));
            }
        }

        internal void SetFieldState(uint fieldId, FieldState state)
        {
            this.dispatcher.Invoke(() => this.events.SetFieldState(this.credential, fieldId, state));
        }

        internal void SetFieldString(uint fieldId, IntPtr value)
        {
            this.dispatcher.Invoke(() => this.events.SetFieldString(this.credential, fieldId, value));
        }

        internal void SetFieldSubmitButton(uint fieldId, uint adjacentTo)
        {
            this.dispatcher.Invoke(() => this.events.SetFieldSubmitButton(this.credential, fieldId, adjacentTo));
        }

        private void EnsureEvents3QueryCompleted()
        {
            if (this.events3QueryCompleted)
            {
                return;
            }

            this.events3 = this.events as ICredentialProviderCredentialEvents3;
            this.events3QueryCompleted = true;
        }
    }
}
