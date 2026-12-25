using System;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal abstract class CredentialTileAdapterBase
    {
        private readonly CredentialTile tile;
        private ICredentialTileAdapter credentialAdapter;

        protected CredentialTileAdapterBase(CredentialTile tile)
        {
            this.tile = tile ?? throw new ArgumentNullException(nameof(tile));
        }

        protected CredentialTile Tile => this.tile;

        protected void SetCredentialAdapter(ICredentialTileAdapter adapter)
        {
            this.credentialAdapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
        }

        public int Advise(IntPtr events)
        {
            int hresult = NativeCredentialEventsBridge.Create(events, this.credentialAdapter, out NativeCredentialEventsBridge bridge);
            if (hresult != HRESULT.S_OK)
            {
                return hresult;
            }

            hresult = this.tile.AdviseNative(bridge, bridge);
            if (hresult != HRESULT.S_OK)
            {
                bridge.Dispose();
            }

            return hresult;
        }

        public int UnAdvise()
        {
            return this.tile.UnAdviseNative();
        }

        public int SetSelected(out int autoLogon)
        {
            return ((ICredentialProviderCredential)this.tile).SetSelected(out autoLogon);
        }

        public int SetDeselected()
        {
            return ((ICredentialProviderCredential)this.tile).SetDeselected();
        }

        public int GetFieldState(uint fieldId, out FieldState fieldState, out FieldInteractiveState fieldInteractiveState)
        {
            return ((ICredentialProviderCredential)this.tile).GetFieldState(fieldId, out fieldState, out fieldInteractiveState);
        }

        public int GetStringValue(uint fieldId, out IntPtr value)
        {
            return ((ICredentialProviderCredential)this.tile).GetStringValue(fieldId, out value);
        }

        public int GetBitmapValue(uint fieldId, out IntPtr bitmap)
        {
            return ((ICredentialProviderCredential)this.tile).GetBitmapValue(fieldId, out bitmap);
        }

        public int GetCheckboxValue(uint fieldId, out int isChecked, out IntPtr label)
        {
            label = IntPtr.Zero;
            int hresult = ((ICredentialProviderCredential)this.tile).GetCheckboxValue(fieldId, out isChecked, out string managedLabel);
            int allocationResult = NativeString.Allocate(managedLabel, out label);
            return allocationResult == HRESULT.S_OK ? hresult : allocationResult;
        }

        public int GetSubmitButtonValue(uint fieldId, out uint adjacentTo)
        {
            return ((ICredentialProviderCredential)this.tile).GetSubmitButtonValue(fieldId, out adjacentTo);
        }

        public int GetComboBoxValueCount(uint fieldId, out uint itemCount, out uint selectedItem)
        {
            return ((ICredentialProviderCredential)this.tile).GetComboBoxValueCount(fieldId, out itemCount, out selectedItem);
        }

        public int GetComboBoxValueAt(uint fieldId, uint item, out IntPtr value)
        {
            value = IntPtr.Zero;
            int hresult = ((ICredentialProviderCredential)this.tile).GetComboBoxValueAt(fieldId, item, out string managedValue);
            int allocationResult = NativeString.Allocate(managedValue, out value);
            return allocationResult == HRESULT.S_OK ? hresult : allocationResult;
        }

        public int SetStringValue(uint fieldId, IntPtr value)
        {
            return ((ICredentialProviderCredential)this.tile).SetStringValue(fieldId, value);
        }

        public int SetCheckboxValue(uint fieldId, int isChecked)
        {
            return ((ICredentialProviderCredential)this.tile).SetCheckboxValue(fieldId, isChecked);
        }

        public int SetComboBoxSelectedValue(uint fieldId, uint selectedItem)
        {
            return ((ICredentialProviderCredential)this.tile).SetComboBoxSelectedValue(fieldId, selectedItem);
        }

        public int CommandLinkClicked(uint fieldId)
        {
            return ((ICredentialProviderCredential)this.tile).CommandLinkClicked(fieldId);
        }

        public int GetSerialization(out SerializationResponse response, out CredentialSerialization serialization, out IntPtr optionalStatusText, out StatusIcon optionalStatusIcon)
        {
            optionalStatusText = IntPtr.Zero;
            int hresult = ((ICredentialProviderCredential)this.tile).GetSerialization(out response, out serialization, out string managedStatusText, out optionalStatusIcon);
            int allocationResult = NativeString.Allocate(managedStatusText, out optionalStatusText);
            return allocationResult == HRESULT.S_OK ? hresult : allocationResult;
        }

        public int ReportResult(int status, int substatus, out IntPtr optionalStatusText, out StatusIcon optionalStatusIcon)
        {
            optionalStatusText = IntPtr.Zero;
            int hresult = ((ICredentialProviderCredential)this.tile).ReportResult(status, substatus, out string managedStatusText, out optionalStatusIcon);
            int allocationResult = NativeString.Allocate(managedStatusText, out optionalStatusText);
            return allocationResult == HRESULT.S_OK ? hresult : allocationResult;
        }

        public int GetUserSid(out IntPtr sid)
        {
            sid = IntPtr.Zero;

            if (!(this.tile is CredentialTile2 tile2))
            {
                return HRESULT.E_NOINTERFACE;
            }

            int hresult = ((ICredentialProviderCredential2)tile2).GetUserSid(out string managedSid);
            int allocationResult = NativeString.Allocate(managedSid, out sid);
            return allocationResult == HRESULT.S_OK ? hresult : allocationResult;
        }

        public int GetBitmapBufferValue(uint fieldId, out uint imageBufferSize, out IntPtr imageBuffer)
        {
            imageBufferSize = 0;
            imageBuffer = IntPtr.Zero;

            if (!(this.tile is CredentialTile3 tile3))
            {
                return HRESULT.E_NOINTERFACE;
            }

            return ((ICredentialProviderCredential3)tile3).GetBitmapBufferValue(fieldId, out imageBufferSize, out imageBuffer);
        }

        public int GetFieldOptions(uint fieldId, out FieldOptions options)
        {
            return ((ICredentialProviderCredentialWithFieldOptions)this.tile).GetFieldOptions(fieldId, out options);
        }
    }
}