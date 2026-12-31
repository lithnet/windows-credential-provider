using System;
using System.Runtime.InteropServices;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    /// <summary>
    /// Records the string passed to <c>SetFieldString</c> and asks an allocator spy to watch its buffer.
    /// </summary>
    internal sealed class FieldStringRecordingEvents : ICredentialProviderCredentialEvents
    {
        private readonly CoTaskMemFreeRecorder recorder;

        public FieldStringRecordingEvents(CoTaskMemFreeRecorder recorder)
        {
            this.recorder = recorder;
        }

        public int SetFieldStringCallCount { get; private set; }

        public IntPtr LastPointer { get; private set; }

        public string LastValue { get; private set; }

        /// <summary>
        /// Gets or sets the number of bytes to watch in the buffer, for values that contain embedded null characters. When zero, the length of the terminated string is used.
        /// </summary>
        public int WatchByteLength { get; set; }

        public int SetFieldString(ICredentialProviderCredential pcpc, uint dwFieldID, IntPtr psz)
        {
            this.SetFieldStringCallCount++;
            this.LastPointer = psz;
            this.LastValue = psz == IntPtr.Zero ? null : Marshal.PtrToStringUni(psz);

            if (psz != IntPtr.Zero)
            {
                int byteLength = this.WatchByteLength > 0 ? this.WatchByteLength : (this.LastValue.Length + 1) * 2;
                this.recorder.Watch(psz, byteLength);
            }

            return 0;
        }

        public int SetFieldState(ICredentialProviderCredential pcpc, uint dwFieldID, FieldState cpfs)
        {
            return 0;
        }

        public int SetFieldInteractiveState(ICredentialProviderCredential pcpc, uint dwFieldID, FieldInteractiveState cpfis)
        {
            return 0;
        }

        public int SetFieldCheckbox(ICredentialProviderCredential pcpc, uint dwFieldID, int bChecked, string pszLabel)
        {
            return 0;
        }

        public int SetFieldBitmap(ICredentialProviderCredential pcpc, uint dwFieldID, IntPtr hbmp)
        {
            return 0;
        }

        public int SetFieldComboBoxSelectedItem(ICredentialProviderCredential pcpc, uint dwFieldID, uint dwSelectedItem)
        {
            return 0;
        }

        public int DeleteFieldComboBoxItem(ICredentialProviderCredential pcpc, uint dwFieldID, uint dwItem)
        {
            return 0;
        }

        public int AppendFieldComboBoxItem(ICredentialProviderCredential pcpc, uint dwFieldID, string pszItem)
        {
            return 0;
        }

        public int SetFieldSubmitButton(ICredentialProviderCredential pcpc, uint dwFieldID, uint dwAdjacentTo)
        {
            return 0;
        }

        public int OnCreatingWindow(out IntPtr phwndOwner)
        {
            phwndOwner = IntPtr.Zero;
            return 0;
        }
    }
}
