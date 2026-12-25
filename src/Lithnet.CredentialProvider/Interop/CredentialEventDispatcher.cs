using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;
using Win32PInvoke = Windows.Win32.PInvoke;

namespace Lithnet.CredentialProvider.Interop
{
    internal sealed unsafe class CredentialEventDispatcher : IDisposable
    {
        private const uint DispatchMessage = 0x8001;

        private static readonly object WindowClassLock = new object();
        private static readonly object WindowRegistryLock = new object();
        private static readonly Dictionary<IntPtr, CredentialEventDispatcher> WindowRegistry = new Dictionary<IntPtr, CredentialEventDispatcher>();
        private static readonly WNDPROC WindowProcedureDelegate = WindowProcedure;
        private static readonly string WindowClassName = $"Lithnet.CredentialProvider.CredentialEventDispatcher.{Guid.NewGuid():N}";

        private static HINSTANCE windowClassInstance;
        private static bool windowClassRegistered;
        private static int windowCount;

        private readonly LinkedList<CredentialEventWorkItem> pendingWork;
        private readonly ICredentialProviderLogger logger;
        private readonly object synchronizationLock;
        private readonly uint ownerThreadId;
        private HWND window;
        private bool disposed;

        internal CredentialEventDispatcher(ICredentialProviderLogger logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.pendingWork = new LinkedList<CredentialEventWorkItem>();
            this.synchronizationLock = new object();
            this.ownerThreadId = Win32PInvoke.GetCurrentThreadId();
            this.window = CreateMessageWindow();

            lock (WindowRegistryLock)
            {
                WindowRegistry.Add(this.window, this);
            }
        }

        public void Dispose()
        {
            if (Win32PInvoke.GetCurrentThreadId() != this.ownerThreadId)
            {
                throw new InvalidOperationException("The credential event dispatcher must be disposed on the thread that received Advise");
            }

            List<CredentialEventWorkItem> canceledWork;

            lock (this.synchronizationLock)
            {
                if (this.disposed)
                {
                    return;
                }

                this.disposed = true;
                canceledWork = new List<CredentialEventWorkItem>(this.pendingWork);
                this.pendingWork.Clear();
            }

            foreach (CredentialEventWorkItem workItem in canceledWork)
            {
                workItem.Cancel();
            }

            HWND currentWindow = this.window;
            this.DestroyMessageWindow(currentWindow);

            lock (WindowRegistryLock)
            {
                WindowRegistry.Remove(currentWindow);
            }

            this.window = default;
        }

        internal void Invoke(Action callback)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            if (Win32PInvoke.GetCurrentThreadId() == this.ownerThreadId)
            {
                lock (this.synchronizationLock)
                {
                    if (this.disposed)
                    {
                        return;
                    }
                }

                callback();
                return;
            }

            using (CredentialEventWorkItem workItem = new CredentialEventWorkItem(callback))
            {
                int postError = 0;

                lock (this.synchronizationLock)
                {
                    if (this.disposed)
                    {
                        return;
                    }

                    LinkedListNode<CredentialEventWorkItem> node = this.pendingWork.AddLast(workItem);

                    if (!Win32PInvoke.PostMessage(this.window, DispatchMessage, default, default))
                    {
                        postError = Marshal.GetLastWin32Error();
                        this.pendingWork.Remove(node);
                        workItem.Cancel();
                    }
                }

                if (postError != 0)
                {
                    throw new Win32Exception(postError, "Unable to dispatch a credential event to the thread that received Advise");
                }

                workItem.Wait();
            }
        }

        private static HWND CreateMessageWindow()
        {
            lock (WindowClassLock)
            {
                EnsureWindowClassRegistered();

                HWND window;

                fixed (char* className = WindowClassName)
                fixed (char* windowName = string.Empty)
                {
                    window = Win32PInvoke.CreateWindowEx(
                        default,
                        className,
                        windowName,
                        default,
                        0,
                        0,
                        0,
                        0,
                        (HWND)new IntPtr(-3),
                        default,
                        windowClassInstance,
                        null);
                }

                if (window.IsNull)
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to create the credential event dispatcher window");
                }

                windowCount++;
                return window;
            }
        }

        private void DestroyMessageWindow(HWND window)
        {
            lock (WindowClassLock)
            {
                if (!Win32PInvoke.DestroyWindow(window))
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to destroy the credential event dispatcher window");
                }

                windowCount--;

                if (windowCount == 0)
                {
                    fixed (char* className = WindowClassName)
                    {
                        if (!Win32PInvoke.UnregisterClass(className, windowClassInstance))
                        {
                            this.logger.LogError(
                                new Win32Exception(Marshal.GetLastWin32Error()),
                                "Unable to unregister the credential event dispatcher window class");
                            return;
                        }
                    }

                    windowClassInstance = default;
                    windowClassRegistered = false;
                }
            }
        }

        private static void EnsureWindowClassRegistered()
        {
            if (windowClassRegistered)
            {
                return;
            }

            windowClassInstance = Win32PInvoke.GetModuleHandle(default(PCWSTR));

            if (windowClassInstance.IsNull)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to get the credential provider host module handle");
            }

            fixed (char* className = WindowClassName)
            {
                WNDCLASSW windowClass = new WNDCLASSW
                {
                    hInstance = windowClassInstance,
                    lpfnWndProc = WindowProcedureDelegate,
                    lpszClassName = className
                };

                if (Win32PInvoke.RegisterClass(in windowClass) == 0)
                {
                    throw new Win32Exception(Marshal.GetLastWin32Error(), "Unable to register the credential event dispatcher window class");
                }
            }

            windowClassRegistered = true;
        }

        private static LRESULT WindowProcedure(HWND window, uint message, WPARAM wParam, LPARAM lParam)
        {
            if (message == DispatchMessage)
            {
                CredentialEventDispatcher dispatcher;

                lock (WindowRegistryLock)
                {
                    WindowRegistry.TryGetValue(window, out dispatcher);
                }

                dispatcher?.DispatchPendingWork();
                return default;
            }

            return Win32PInvoke.DefWindowProc(window, message, wParam, lParam);
        }

        private void DispatchPendingWork()
        {
            while (true)
            {
                CredentialEventWorkItem workItem;

                lock (this.synchronizationLock)
                {
                    if (this.disposed || this.pendingWork.First == null)
                    {
                        return;
                    }

                    workItem = this.pendingWork.First.Value;
                    this.pendingWork.RemoveFirst();
                }

                workItem.Execute();
            }
        }
    }
}
