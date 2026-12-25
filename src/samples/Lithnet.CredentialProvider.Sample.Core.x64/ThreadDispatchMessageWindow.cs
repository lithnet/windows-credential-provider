using System;
using System.Windows.Forms;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Lithnet.CredentialProvider.Samples
{
    internal sealed class ThreadDispatchMessageWindow : NativeWindow, IDisposable
    {
        private const int ProbeMessage = 0x8000 + 0x4C50;
        private readonly Action messageReceived;
        private bool disposed;

        internal ThreadDispatchMessageWindow(Action messageReceived)
        {
            this.messageReceived = messageReceived ?? throw new ArgumentNullException(nameof(messageReceived));

            CreateParams parameters = new CreateParams
            {
                Caption = "Lithnet credential thread dispatch probe",
                Parent = new IntPtr(-3)
            };

            this.CreateHandle(parameters);
        }

        internal IntPtr WindowHandle => this.Handle;

        internal bool Post()
        {
            if (this.disposed || this.Handle == IntPtr.Zero)
            {
                return false;
            }

            return PInvoke.PostMessage(new HWND(this.Handle), ProbeMessage, default, default);
        }

        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;

            if (this.Handle != IntPtr.Zero)
            {
                this.DestroyHandle();
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == ProbeMessage)
            {
                this.messageReceived();
                return;
            }

            base.WndProc(ref message);
        }
    }
}
