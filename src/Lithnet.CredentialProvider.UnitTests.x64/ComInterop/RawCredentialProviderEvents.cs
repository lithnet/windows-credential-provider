using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    /// <summary>
    /// A native ICredentialProviderEvents implementation that counts its references and CredentialsChanged calls.
    /// </summary>
    internal sealed class RawCredentialProviderEvents : IDisposable
    {
        public static readonly Guid ICredentialProviderEvents = new Guid("34201E5A-A787-41A3-A5A4-BD6DCF2A854E");

        private const int SlotCount = 4;

        private readonly RawQueryInterfaceDelegate queryInterfaceDelegate;
        private readonly RawReferenceDelegate addRefDelegate;
        private readonly RawReferenceDelegate releaseDelegate;
        private readonly RawCredentialsChangedDelegate credentialsChangedDelegate;

        private IntPtr vtable;
        private IntPtr eventsInterface;
        private int referenceCount;
        private int credentialsChangedCallCount;
        private long lastAdviseContext;
        private int ownerReferenceReleased;

        public RawCredentialProviderEvents()
        {
            this.referenceCount = 1;
            this.queryInterfaceDelegate = this.QueryInterface;
            this.addRefDelegate = this.AddRef;
            this.releaseDelegate = this.Release;
            this.credentialsChangedDelegate = this.CredentialsChanged;

            this.vtable = Marshal.AllocHGlobal(SlotCount * IntPtr.Size);
            Marshal.WriteIntPtr(this.vtable, 0 * IntPtr.Size, Marshal.GetFunctionPointerForDelegate(this.queryInterfaceDelegate));
            Marshal.WriteIntPtr(this.vtable, 1 * IntPtr.Size, Marshal.GetFunctionPointerForDelegate(this.addRefDelegate));
            Marshal.WriteIntPtr(this.vtable, 2 * IntPtr.Size, Marshal.GetFunctionPointerForDelegate(this.releaseDelegate));
            Marshal.WriteIntPtr(this.vtable, 3 * IntPtr.Size, Marshal.GetFunctionPointerForDelegate(this.credentialsChangedDelegate));

            this.eventsInterface = Marshal.AllocHGlobal(IntPtr.Size);
            Marshal.WriteIntPtr(this.eventsInterface, this.vtable);
        }

        public IntPtr Interface => this.eventsInterface;

        public int CurrentReferenceCount => Volatile.Read(ref this.referenceCount);

        public int CredentialsChangedCallCount => Volatile.Read(ref this.credentialsChangedCallCount);

        public IntPtr LastAdviseContext => new IntPtr(Interlocked.Read(ref this.lastAdviseContext));

        public void Dispose()
        {
            if (Interlocked.Exchange(ref this.ownerReferenceReleased, 1) == 0)
            {
                this.Release(IntPtr.Zero);
            }
        }

        private int QueryInterface(IntPtr instance, ref Guid interfaceId, out IntPtr interfacePointer)
        {
            interfacePointer = IntPtr.Zero;

            if (interfaceId != RawCredentialEventAbi.IUnknown && interfaceId != ICredentialProviderEvents)
            {
                return RawCredentialEventAbi.E_NOINTERFACE;
            }

            interfacePointer = this.eventsInterface;
            this.AddRef(instance);
            return CredentialProviderAbi.S_OK;
        }

        private uint AddRef(IntPtr instance)
        {
            return checked((uint)Interlocked.Increment(ref this.referenceCount));
        }

        private uint Release(IntPtr instance)
        {
            int result = Interlocked.Decrement(ref this.referenceCount);

            if (result == 0)
            {
                Marshal.FreeHGlobal(this.eventsInterface);
                Marshal.FreeHGlobal(this.vtable);
                this.eventsInterface = IntPtr.Zero;
                this.vtable = IntPtr.Zero;
            }

            return checked((uint)result);
        }

        private int CredentialsChanged(IntPtr instance, IntPtr adviseContext)
        {
            Interlocked.Exchange(ref this.lastAdviseContext, adviseContext.ToInt64());
            Interlocked.Increment(ref this.credentialsChangedCallCount);
            return CredentialProviderAbi.S_OK;
        }
    }
}
