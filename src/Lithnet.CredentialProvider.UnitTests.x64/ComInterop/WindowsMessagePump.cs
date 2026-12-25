using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;
using Win32PInvoke = Windows.Win32.PInvoke;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    internal static class WindowsMessagePump
    {
        internal static void RunUntilCompleted(Task task, TimeSpan timeout)
        {
            if (task == null)
            {
                throw new ArgumentNullException(nameof(task));
            }

            Stopwatch stopwatch = Stopwatch.StartNew();

            while (!task.IsCompleted)
            {
                bool processedMessage = false;

                while (Win32PInvoke.PeekMessage(out MSG message, default, 0, 0, PEEK_MESSAGE_REMOVE_TYPE.PM_REMOVE))
                {
                    Win32PInvoke.TranslateMessage(in message);
                    Win32PInvoke.DispatchMessage(in message);
                    processedMessage = true;
                }

                if (stopwatch.Elapsed > timeout)
                {
                    throw new TimeoutException("The credential callback did not complete while the Advise thread was pumping messages");
                }

                if (!processedMessage)
                {
                    Thread.Sleep(1);
                }
            }

            task.GetAwaiter().GetResult();
        }
    }
}
