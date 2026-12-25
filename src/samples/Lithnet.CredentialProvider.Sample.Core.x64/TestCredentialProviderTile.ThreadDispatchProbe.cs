using System.ComponentModel;
using System.Threading;

namespace Lithnet.CredentialProvider.Samples
{
    public partial class TestCredentialProviderTile
    {
        private CheckboxControl threadDispatchCheckbox;
        private int threadDispatchGeneration;
        private int threadDispatchUnloaded;

        public override void OnLoad()
        {
            base.OnLoad();

            this.DetachThreadDispatchProbe();
            ThreadDispatchProbeLog.Reset();
            Volatile.Write(ref this.threadDispatchUnloaded, 0);

            this.threadDispatchCheckbox = this.Controls.GetControl<CheckboxControl>(ControlKeys.Checkbox);
            this.threadDispatchCheckbox.PropertyChanged += this.ThreadDispatchCheckboxPropertyChanged;
            this.Controls.GetControl<SmallLabelControl>(ControlKeys.LabelSmallHeading).Label =
                "Toggle the checkbox to test a background update";

            string message = $"THREAD_DISPATCH_PROBE Ready ManagedThread={Thread.CurrentThread.ManagedThreadId}";
            this.logger.LogInformation(message);
            ThreadDispatchProbeLog.Write(message);
        }

        public override void OnUnload()
        {
            Volatile.Write(ref this.threadDispatchUnloaded, 1);
            Interlocked.Increment(ref this.threadDispatchGeneration);
            this.DetachThreadDispatchProbe();
            base.OnUnload();
        }

        private void DetachThreadDispatchProbe()
        {
            if (this.threadDispatchCheckbox != null)
            {
                this.threadDispatchCheckbox.PropertyChanged -= this.ThreadDispatchCheckboxPropertyChanged;
                this.threadDispatchCheckbox = null;
            }
        }

        private void ThreadDispatchCheckboxPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(CheckboxControl.IsChecked))
            {
                return;
            }

            int generation = Interlocked.Increment(ref this.threadDispatchGeneration);
            bool isChecked = this.threadDispatchCheckbox.IsChecked;
            string state = isChecked ? "checked" : "cleared";

            this.Controls.GetControl<SmallLabelControl>(ControlKeys.LabelSmallHeading).Label =
                $"Background update queued for {state}";

            ThreadPool.QueueUserWorkItem(_ => this.RunBackgroundUpdate(generation, state));
        }

        private void RunBackgroundUpdate(int generation, string state)
        {
            Thread.Sleep(750);

            if (Volatile.Read(ref this.threadDispatchUnloaded) != 0 ||
                generation != Volatile.Read(ref this.threadDispatchGeneration))
            {
                return;
            }

            string startMessage = $"THREAD_DISPATCH_PROBE BackgroundUpdateStart State={state} ManagedThread={Thread.CurrentThread.ManagedThreadId}";
            this.logger.LogInformation(startMessage);
            ThreadDispatchProbeLog.Write(startMessage);

            try
            {
                this.Controls.GetControl<SmallLabelControl>(ControlKeys.LabelSmallHeading).Label =
                    $"Background update completed for {state}";

                string completeMessage = $"THREAD_DISPATCH_PROBE BackgroundUpdateComplete State={state} ManagedThread={Thread.CurrentThread.ManagedThreadId}";
                this.logger.LogInformation(completeMessage);
                ThreadDispatchProbeLog.Write(completeMessage);
            }
            catch (System.Exception ex)
            {
                this.logger.LogError(ex, "THREAD_DISPATCH_PROBE Background update failed");
                ThreadDispatchProbeLog.Write($"THREAD_DISPATCH_PROBE BackgroundUpdateFailed State={state} {ex}");
            }
        }
    }
}
