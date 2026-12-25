using System;
using System.Diagnostics;
using System.Threading;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;

namespace Lithnet.CredentialProvider.Samples
{
    internal sealed unsafe class ThreadDispatchProbe : IDisposable
    {
        private readonly Func<IntPtr> getParentWindow;
        private readonly Action<string> log;
        private readonly Action successfulDispatch;
        private readonly Stopwatch stopwatch;
        private ThreadDispatchMessageWindow messageWindow;
        private uint adviseThreadId;
        private int disposed;

        internal ThreadDispatchProbe(Func<IntPtr> getParentWindow, Action<string> log, Action successfulDispatch)
        {
            this.getParentWindow = getParentWindow ?? throw new ArgumentNullException(nameof(getParentWindow));
            this.log = log ?? throw new ArgumentNullException(nameof(log));
            this.successfulDispatch = successfulDispatch ?? throw new ArgumentNullException(nameof(successfulDispatch));
            this.stopwatch = Stopwatch.StartNew();
        }

        internal void Start()
        {
            this.adviseThreadId = PInvoke.GetCurrentThreadId();
            string synchronizationContext = SynchronizationContext.Current == null
                ? "<null>"
                : SynchronizationContext.Current.GetType().FullName;

            HRESULT apartmentResult = PInvoke.CoGetApartmentType(out APTTYPE apartmentType, out APTTYPEQUALIFIER apartmentQualifier);
            IntPtr parentWindow = this.getParentWindow();
            uint parentProcessId;
            uint parentWindowThreadId = PInvoke.GetWindowThreadProcessId(new HWND(parentWindow), &parentProcessId);

            this.messageWindow = new ThreadDispatchMessageWindow(this.OnMessageReceived);
            uint probeProcessId;
            uint probeWindowThreadId = PInvoke.GetWindowThreadProcessId(new HWND(this.messageWindow.WindowHandle), &probeProcessId);

            this.log(
                $"THREAD_DISPATCH_PROBE Start ElapsedMs={this.stopwatch.ElapsedMilliseconds} " +
                $"AdviseThread={this.adviseThreadId} ApartmentHResult=0x{apartmentResult.Value:X8} " +
                $"Apartment={apartmentType} ApartmentQualifier={apartmentQualifier} " +
                $"SynchronizationContext={synchronizationContext} ParentHwnd=0x{parentWindow.ToInt64():X} " +
                $"ParentWindowThread={parentWindowThreadId} ParentProcess={parentProcessId} " +
                $"ProbeHwnd=0x{this.messageWindow.WindowHandle.ToInt64():X} " +
                $"ProbeWindowThread={probeWindowThreadId} ProbeProcess={probeProcessId}");

            ThreadPool.QueueUserWorkItem(this.PostFromWorker);
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref this.disposed, 1) != 0)
            {
                return;
            }

            uint disposeThreadId = PInvoke.GetCurrentThreadId();
            this.log(
                $"THREAD_DISPATCH_PROBE Dispose ElapsedMs={this.stopwatch.ElapsedMilliseconds} " +
                $"DisposeThread={disposeThreadId} SameAsAdvise={disposeThreadId == this.adviseThreadId}");

            this.messageWindow?.Dispose();
            this.messageWindow = null;
        }

        private void OnMessageReceived()
        {
            if (Volatile.Read(ref this.disposed) != 0)
            {
                return;
            }

            uint dispatchThreadId = PInvoke.GetCurrentThreadId();
            bool sameThread = dispatchThreadId == this.adviseThreadId;

            this.log(
                $"THREAD_DISPATCH_PROBE Dispatch ElapsedMs={this.stopwatch.ElapsedMilliseconds} " +
                $"DispatchThread={dispatchThreadId} SameAsAdvise={sameThread}");

            if (sameThread)
            {
                this.successfulDispatch();
            }
        }

        private void PostFromWorker(object state)
        {
            Thread.Sleep(500);

            if (Volatile.Read(ref this.disposed) != 0)
            {
                return;
            }

            uint workerThreadId = PInvoke.GetCurrentThreadId();
            bool posted = this.messageWindow != null && this.messageWindow.Post();

            this.log(
                $"THREAD_DISPATCH_PROBE Post ElapsedMs={this.stopwatch.ElapsedMilliseconds} " +
                $"WorkerThread={workerThreadId} SameAsAdvise={workerThreadId == this.adviseThreadId} Posted={posted}");
        }
    }
}
