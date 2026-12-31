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
        private readonly List<IntPtr> allocatedBySize = new List<IntPtr>();

        private readonly Dictionary<IntPtr, int> padded = new Dictionary<IntPtr, int>();
        private readonly List<bool> padIntactAtFree = new List<bool>();

        private const byte PadPattern = 0xA5;

        [ThreadStatic]
        private static bool pendingWatchedAllocation;

        [ThreadStatic]
        private static bool pendingPaddedAllocation;

        private int watchedAllocationSize;
        private int paddedAllocationSize;
        private int padByteCount;
        private Action paddedAllocationCallback;
        private bool registered;

        static CoTaskMemFreeRecorder()
        {
            // Freed strings held in the OLE string cache keep a spy revocation pending, which makes the next
            // registration fail. Disabling the cache lets each recorder register and revoke cleanly.
            SetOaNoCache();
        }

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

        /// <summary>
        /// Watches every task memory block subsequently allocated with exactly the specified size.
        /// </summary>
        public void WatchAllocationsOfSize(int byteLength)
        {
            lock (this.syncRoot)
            {
                this.watchedAllocationSize = byteLength;
            }
        }

        /// <summary>
        /// Gets the contents, captured immediately before release, of each freed block that was watched by allocation size.
        /// </summary>
        public IList<byte[]> GetFreedAllocationsOfWatchedSize()
        {
            lock (this.syncRoot)
            {
                List<byte[]> results = new List<byte[]>();

                foreach (IntPtr block in this.allocatedBySize)
                {
                    if (this.freed.TryGetValue(block, out byte[] contents))
                    {
                        results.Add(contents);
                    }
                }

                return results;
            }
        }

        /// <summary>
        /// Adds a guard pad after the next task memory block allocated with exactly the specified size, and invokes a callback once that block has been allocated.
        /// </summary>
        /// <remarks>
        /// The pad is filled with a known pattern and checked when the block is freed, so writes past the requested size can be detected.
        /// </remarks>
        public void PadNextAllocationOfSize(int byteLength, int padBytes, Action onAllocated)
        {
            lock (this.syncRoot)
            {
                this.paddedAllocationSize = byteLength;
                this.padByteCount = padBytes;
                this.paddedAllocationCallback = onAllocated;
            }
        }

        /// <summary>
        /// Gets a value for each padded block that has been freed, indicating whether its guard pad was unchanged at the time of the free.
        /// </summary>
        public IList<bool> GetPadIntactResults()
        {
            lock (this.syncRoot)
            {
                return new List<bool>(this.padIntactAtFree);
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
            lock (this.syncRoot)
            {
                pendingWatchedAllocation = this.watchedAllocationSize > 0 && cbRequest.ToUInt64() == (ulong)this.watchedAllocationSize;
                pendingPaddedAllocation = this.paddedAllocationSize > 0 && cbRequest.ToUInt64() == (ulong)this.paddedAllocationSize;

                if (pendingPaddedAllocation)
                {
                    return new UIntPtr(cbRequest.ToUInt64() + (ulong)this.padByteCount);
                }
            }

            return cbRequest;
        }

        public IntPtr PostAlloc(IntPtr pActual)
        {
            Action callback = null;

            if (pendingWatchedAllocation && pActual != IntPtr.Zero)
            {
                lock (this.syncRoot)
                {
                    this.watched[pActual] = this.watchedAllocationSize;
                    this.allocatedBySize.Add(pActual);
                }
            }

            if (pendingPaddedAllocation && pActual != IntPtr.Zero)
            {
                lock (this.syncRoot)
                {
                    for (int i = 0; i < this.padByteCount; i++)
                    {
                        Marshal.WriteByte(pActual, this.paddedAllocationSize + i, PadPattern);
                    }

                    this.padded[pActual] = this.paddedAllocationSize;
                    callback = this.paddedAllocationCallback;
                    this.paddedAllocationSize = 0;
                    this.paddedAllocationCallback = null;
                }
            }

            pendingWatchedAllocation = false;
            pendingPaddedAllocation = false;

            callback?.Invoke();

            return pActual;
        }

        public IntPtr PreFree(IntPtr pRequest, int fSpyed)
        {
            if (pRequest != IntPtr.Zero)
            {
                lock (this.syncRoot)
                {
                    if (this.padded.TryGetValue(pRequest, out int paddedSize))
                    {
                        bool intact = true;

                        for (int i = 0; i < this.padByteCount; i++)
                        {
                            if (Marshal.ReadByte(pRequest, paddedSize + i) != PadPattern)
                            {
                                intact = false;
                                break;
                            }
                        }

                        this.padIntactAtFree.Add(intact);
                        this.padded.Remove(pRequest);
                    }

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

        [DllImport("oleaut32.dll")]
        private static extern void SetOaNoCache();
    }
}
