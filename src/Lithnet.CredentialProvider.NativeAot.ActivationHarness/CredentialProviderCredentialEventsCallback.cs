using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    [GeneratedComClass]
    internal sealed partial class CredentialProviderCredentialEventsCallback : INativeCredentialProviderCredentialEvents, INativeCredentialProviderCredentialEvents2, INativeCredentialProviderCredentialEvents3
    {
        private const int EFail = unchecked((int)0x80004005);
        private const int EPointer = unchecked((int)0x80004003);
        private const int SOk = 0;
        private byte[] lastBitmapBuffer;

        internal int BeginFieldUpdatesCallCount { get; private set; }

        internal int EndFieldUpdatesCallCount { get; private set; }

        internal IntPtr LastFieldOptionsCredential { get; private set; }

        internal IntPtr LastFieldBitmapBufferCredential { get; private set; }

        internal uint LastBitmapBufferFieldId { get; private set; }

        internal byte[] LastBitmapBuffer => this.lastBitmapBuffer == null ? null : (byte[])this.lastBitmapBuffer.Clone();

        internal int SetFieldBitmapBufferCallCount { get; private set; }

        internal IntPtr LastFieldStateCredential { get; private set; }

        internal int SetFieldOptionsCallCount { get; private set; }

        internal int SetFieldStateCallCount { get; private set; }

        public int SetFieldState(IntPtr credential, uint fieldId, int fieldState)
        {
            this.SetFieldStateCallCount++;
            this.LastFieldStateCredential = credential;
            return SOk;
        }

        public int SetFieldInteractiveState(IntPtr credential, uint fieldId, int fieldInteractiveState)
        {
            return SOk;
        }

        public int SetFieldString(IntPtr credential, uint fieldId, IntPtr value)
        {
            return SOk;
        }

        public int SetFieldCheckbox(IntPtr credential, uint fieldId, int isChecked, IntPtr label)
        {
            return SOk;
        }

        public int SetFieldBitmap(IntPtr credential, uint fieldId, IntPtr bitmap)
        {
            return SOk;
        }

        public int SetFieldComboBoxSelectedItem(IntPtr credential, uint fieldId, uint selectedItem)
        {
            return SOk;
        }

        public int DeleteFieldComboBoxItem(IntPtr credential, uint fieldId, uint item)
        {
            return SOk;
        }

        public int AppendFieldComboBoxItem(IntPtr credential, uint fieldId, IntPtr item)
        {
            return SOk;
        }

        public int SetFieldSubmitButton(IntPtr credential, uint fieldId, uint adjacentTo)
        {
            return SOk;
        }

        public int OnCreatingWindow(out IntPtr ownerWindow)
        {
            ownerWindow = IntPtr.Zero;
            return SOk;
        }

        public int BeginFieldUpdates()
        {
            this.BeginFieldUpdatesCallCount++;
            return SOk;
        }

        public int EndFieldUpdates()
        {
            this.EndFieldUpdatesCallCount++;
            return SOk;
        }

        public int SetFieldOptions(IntPtr credential, uint fieldId, int options)
        {
            this.SetFieldOptionsCallCount++;
            this.LastFieldOptionsCredential = credential;
            return SOk;
        }

        public int SetFieldBitmapBuffer(IntPtr credential, uint fieldId, uint imageBufferSize, IntPtr imageBuffer)
        {
            if (imageBufferSize > 0 && imageBuffer == IntPtr.Zero)
            {
                return EPointer;
            }

            try
            {
                byte[] buffer = new byte[checked((int)imageBufferSize)];
                if (buffer.Length > 0)
                {
                    Marshal.Copy(imageBuffer, buffer, 0, buffer.Length);
                }

                this.LastFieldBitmapBufferCredential = credential;
                this.LastBitmapBufferFieldId = fieldId;
                this.lastBitmapBuffer = buffer;
                this.SetFieldBitmapBufferCallCount++;
                return SOk;
            }
            catch
            {
                return EFail;
            }
        }
    }
}
