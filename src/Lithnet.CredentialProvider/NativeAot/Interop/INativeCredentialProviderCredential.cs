using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.Interop
{
    [GeneratedComInterface]
    [Guid("63913A93-40C1-481A-818D-4072FF8C70CC")]
    internal partial interface INativeCredentialProviderCredential
    {
        [PreserveSig]
        int Advise(IntPtr events);

        [PreserveSig]
        int UnAdvise();

        [PreserveSig]
        int SetSelected(out int autoLogon);

        [PreserveSig]
        int SetDeselected();

        [PreserveSig]
        int GetFieldState(uint fieldId, out FieldState fieldState, out FieldInteractiveState fieldInteractiveState);

        [PreserveSig]
        int GetStringValue(uint fieldId, out IntPtr value);

        [PreserveSig]
        int GetBitmapValue(uint fieldId, out IntPtr bitmap);

        [PreserveSig]
        int GetCheckboxValue(uint fieldId, out int isChecked, out IntPtr label);

        [PreserveSig]
        int GetSubmitButtonValue(uint fieldId, out uint adjacentTo);

        [PreserveSig]
        int GetComboBoxValueCount(uint fieldId, out uint itemCount, out uint selectedItem);

        [PreserveSig]
        int GetComboBoxValueAt(uint fieldId, uint item, out IntPtr value);

        [PreserveSig]
        int SetStringValue(uint fieldId, IntPtr value);

        [PreserveSig]
        int SetCheckboxValue(uint fieldId, int isChecked);

        [PreserveSig]
        int SetComboBoxSelectedValue(uint fieldId, uint selectedItem);

        [PreserveSig]
        int CommandLinkClicked(uint fieldId);

        [PreserveSig]
        int GetSerialization(out SerializationResponse response, out CredentialSerialization serialization, out IntPtr optionalStatusText, out StatusIcon optionalStatusIcon);

        [PreserveSig]
        int ReportResult(int status, int substatus, out IntPtr optionalStatusText, out StatusIcon optionalStatusIcon);
    }
}