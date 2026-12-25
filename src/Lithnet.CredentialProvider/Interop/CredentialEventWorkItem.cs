using System;
using System.Runtime.ExceptionServices;
using System.Threading;

namespace Lithnet.CredentialProvider.Interop
{
    internal sealed class CredentialEventWorkItem : IDisposable
    {
        private readonly Action callback;
        private readonly ManualResetEventSlim completed;
        private ExceptionDispatchInfo exception;
        private int state;

        internal CredentialEventWorkItem(Action callback)
        {
            this.callback = callback ?? throw new ArgumentNullException(nameof(callback));
            this.completed = new ManualResetEventSlim(false);
        }

        public void Dispose()
        {
            this.completed.Dispose();
        }

        internal void Cancel()
        {
            if (Interlocked.CompareExchange(ref this.state, 2, 0) == 0)
            {
                this.completed.Set();
            }
        }

        internal void Execute()
        {
            if (Interlocked.CompareExchange(ref this.state, 1, 0) != 0)
            {
                return;
            }

            try
            {
                this.callback();
            }
            catch (Exception ex)
            {
                this.exception = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                this.completed.Set();
            }
        }

        internal void Wait()
        {
            this.completed.Wait();
            this.exception?.Throw();
        }
    }
}
