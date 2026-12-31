using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    /// <summary>
    /// Allocates native memory that is followed by an inaccessible guard page, so that any read past the end of the data faults.
    /// </summary>
    internal sealed class GuardedNativeBuffer : IDisposable
    {
        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_NOACCESS = 0x01;
        private const uint PAGE_READONLY = 0x02;
        private const uint PAGE_READWRITE = 0x04;
        private const int PageSize = 4096;

        private IntPtr allocation;
        private readonly int dataPages;

        private GuardedNativeBuffer(int dataLength)
        {
            this.dataPages = (dataLength + PageSize - 1) / PageSize;
            int totalLength = (this.dataPages + 1) * PageSize;

            this.allocation = VirtualAlloc(IntPtr.Zero, (UIntPtr)totalLength, MEM_RESERVE | MEM_COMMIT, PAGE_READWRITE);
            if (this.allocation == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }

            this.Protect(IntPtr.Add(this.allocation, this.dataPages * PageSize), PageSize, PAGE_NOACCESS);
            this.Value = IntPtr.Add(this.allocation, (this.dataPages * PageSize) - dataLength);
        }

        /// <summary>
        /// Gets the address of the data, which ends immediately before the guard page.
        /// </summary>
        public IntPtr Value { get; }

        /// <summary>
        /// Creates a read-only buffer holding the specified null-terminated string.
        /// </summary>
        public static GuardedNativeBuffer CreateReadOnlyString(string value)
        {
            char[] data = (value + "\0").ToCharArray();
            GuardedNativeBuffer buffer = new GuardedNativeBuffer(data.Length * 2);
            Marshal.Copy(data, 0, buffer.Value, data.Length);
            buffer.MakeReadOnly();
            return buffer;
        }

        /// <summary>
        /// Creates a read-only buffer filled with the specified number of characters and no null terminator.
        /// </summary>
        public static GuardedNativeBuffer CreateReadOnlyUnterminated(char fill, int length)
        {
            char[] data = new string(fill, length).ToCharArray();
            GuardedNativeBuffer buffer = new GuardedNativeBuffer(data.Length * 2);
            Marshal.Copy(data, 0, buffer.Value, data.Length);
            buffer.MakeReadOnly();
            return buffer;
        }

        /// <summary>
        /// Creates a read-only buffer holding the specified bytes.
        /// </summary>
        public static GuardedNativeBuffer CreateReadOnlyBytes(byte[] data)
        {
            GuardedNativeBuffer buffer = new GuardedNativeBuffer(data.Length);

            if (data.Length > 0)
            {
                Marshal.Copy(data, 0, buffer.Value, data.Length);
            }

            buffer.MakeReadOnly();
            return buffer;
        }

        /// <summary>
        /// Reads the characters currently held in the data region.
        /// </summary>
        public string ReadString(int length)
        {
            return Marshal.PtrToStringUni(this.Value, length);
        }

        public void Dispose()
        {
            if (this.allocation != IntPtr.Zero)
            {
                VirtualFree(this.allocation, UIntPtr.Zero, MEM_RELEASE);
                this.allocation = IntPtr.Zero;
            }
        }

        private void MakeReadOnly()
        {
            this.Protect(this.allocation, this.dataPages * PageSize, PAGE_READONLY);
        }

        private void Protect(IntPtr address, int length, uint protection)
        {
            if (!VirtualProtect(address, (UIntPtr)length, protection, out _))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAlloc(IntPtr address, UIntPtr size, uint allocationType, uint protection);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool VirtualProtect(IntPtr address, UIntPtr size, uint newProtection, out uint oldProtection);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool VirtualFree(IntPtr address, UIntPtr size, uint freeType);
    }
}
