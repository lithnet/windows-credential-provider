using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [GeneratedComInterface]
    [Guid("FA6FA76B-66B7-4B11-95F1-86171118E816")]
    internal partial interface INativeCredentialProviderCredentialEvents
    {
        [PreserveSig]
        int SetFieldState(IntPtr credential, uint fieldId, int fieldState);

        [PreserveSig]
        int SetFieldInteractiveState(IntPtr credential, uint fieldId, int fieldInteractiveState);

        [PreserveSig]
        int SetFieldString(IntPtr credential, uint fieldId, IntPtr value);

        [PreserveSig]
        int SetFieldCheckbox(IntPtr credential, uint fieldId, int isChecked, IntPtr label);

        [PreserveSig]
        int SetFieldBitmap(IntPtr credential, uint fieldId, IntPtr bitmap);

        [PreserveSig]
        int SetFieldComboBoxSelectedItem(IntPtr credential, uint fieldId, uint selectedItem);

        [PreserveSig]
        int DeleteFieldComboBoxItem(IntPtr credential, uint fieldId, uint item);

        [PreserveSig]
        int AppendFieldComboBoxItem(IntPtr credential, uint fieldId, IntPtr item);

        [PreserveSig]
        int SetFieldSubmitButton(IntPtr credential, uint fieldId, uint adjacentTo);

        [PreserveSig]
        int OnCreatingWindow(out IntPtr ownerWindow);
    }
}