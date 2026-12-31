using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    /// <summary>
    /// Records when watched task memory blocks are freed, and captures their contents immediately before the free.
    /// </summary>
    /// <remarks>
    /// The recorder is installed as the process COM allocator spy, so it observes every <c>CoTaskMemFree</c> call
    /// without reading memory after it has been released. Only one spy can be registered in a process at a time.
    /// </remarks>
    [ComVisible(true)]
    internal sealed class CoTaskMemFreeRecorder : IMallocSpy, IDisposable
    {
        private const int CO_E_OBJISREG = unchecked((int)0x800401FB);

        private readonly object syncRoot = new object();
        private readonly Dictionary<IntPtr, int> watched = new Dictionary<IntPtr, int>();
        private readonly Dictionary<IntPtr, byte[]> freed = new Dictionary<IntPtr, byte[]>();
        private bool registered;

        public CoTaskMemFreeRecorder()
        {
            int hresult = CoRegisterMallocSpy(this);
            if (hresult == CO_E_OBJISREG)
            {
                throw new InvalidOperationException("Another allocator spy is already registered in this process.");
            }

            Marshal.ThrowExceptionForHR(hresult);
            this.registered = true;
        }

        public void Watch(IntPtr block, int byteLength)
        {
            if (block == IntPtr.Zero)
            {
                return;
            }

            lock (this.syncRoot)
            {
                this.watched[block] = byteLength;
            }
        }

        public bool TryGetContentsAtFree(IntPtr block, out byte[] contents)
        {
            lock (this.syncRoot)
            {
                return this.freed.TryGetValue(block, out contents);
            }
        }

        public void Dispose()
        {
            if (this.registered)
            {
                this.registered = false;

                // CoRevokeMallocSpy defers the revocation until blocks allocated while the spy was registered are freed.
                CoRevokeMallocSpy();
            }
        }

        public UIntPtr PreAlloc(UIntPtr cbRequest)
        {
            return cbRequest;
        }

        public IntPtr PostAlloc(IntPtr pActual)
        {
            return pActual;
        }

        public IntPtr PreFree(IntPtr pRequest, int fSpyed)
        {
            if (pRequest != IntPtr.Zero)
            {
                lock (this.syncRoot)
                {
                    if (this.watched.TryGetValue(pRequest, out int byteLength))
                    {
                        byte[] contents = new byte[byteLength];
                        Marshal.Copy(pRequest, contents, 0, byteLength);
                        this.freed[pRequest] = contents;
                        this.watched.Remove(pRequest);
                    }
                }
            }

            return pRequest;
        }

        public void PostFree(int fSpyed)
        {
        }

        public UIntPtr PreRealloc(IntPtr pRequest, UIntPtr cbRequest, out IntPtr ppNewRequest, int fSpyed)
        {
            ppNewRequest = pRequest;
            return cbRequest;
        }

        public IntPtr PostRealloc(IntPtr pActual, int fSpyed)
        {
            return pActual;
        }

        public IntPtr PreGetSize(IntPtr pRequest, int fSpyed)
        {
            return pRequest;
        }

        public UIntPtr PostGetSize(UIntPtr cbActual, int fSpyed)
        {
            return cbActual;
        }

        public IntPtr PreDidAlloc(IntPtr pRequest, int fSpyed)
        {
            return pRequest;
        }

        public int PostDidAlloc(IntPtr pRequest, int fSpyed, int fActual)
        {
            return fActual;
        }

        public void PreHeapMinimize()
        {
        }

        public void PostHeapMinimize()
        {
        }

        [DllImport("ole32.dll")]
        private static extern int CoRegisterMallocSpy([MarshalAs(UnmanagedType.Interface)] IMallocSpy pMallocSpy);

        [DllImport("ole32.dll")]
        private static extern int CoRevokeMallocSpy();
    }
}
