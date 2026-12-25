using System;
using System.Runtime.InteropServices;
using Lithnet.CredentialProvider.Interop;

namespace Lithnet.CredentialProvider.NativeAot
{
    internal static class NativeString
    {
        internal static int Allocate(string value, out IntPtr pointer)
        {
            pointer = IntPtr.Zero;

            if (value == null)
            {
                return HRESULT.S_OK;
            }

            try
            {
                pointer = Marshal.StringToCoTaskMemUni(value);
                return HRESULT.S_OK;
            }
            catch (OutOfMemoryException)
            {
                pointer = IntPtr.Zero;
                return HRESULT.E_OUTOFMEMORY;
            }
        }
    }
}