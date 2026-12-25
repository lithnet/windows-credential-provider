using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [GeneratedComInterface]
    [Guid("2D8DEEB8-1322-4973-8DF9-B282F2468290")]
    internal partial interface INativeCredentialProviderCredentialEvents3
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

        [PreserveSig]
        int BeginFieldUpdates();

        [PreserveSig]
        int EndFieldUpdates();

        [PreserveSig]
        int SetFieldOptions(IntPtr credential, uint fieldId, int options);

        [PreserveSig]
        int SetFieldBitmapBuffer(IntPtr credential, uint fieldId, uint imageBufferSize, IntPtr imageBuffer);
    }
}
