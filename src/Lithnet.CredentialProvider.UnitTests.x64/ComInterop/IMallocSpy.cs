using System;
using System.Runtime.InteropServices;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [ComImport]
    [Guid("0000001D-0000-0000-C000-000000000046")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMallocSpy
    {
        [PreserveSig]
        UIntPtr PreAlloc(UIntPtr cbRequest);

        [PreserveSig]
        IntPtr PostAlloc(IntPtr pActual);

        [PreserveSig]
        IntPtr PreFree(IntPtr pRequest, int fSpyed);

        [PreserveSig]
        void PostFree(int fSpyed);

        [PreserveSig]
        UIntPtr PreRealloc(IntPtr pRequest, UIntPtr cbRequest, out IntPtr ppNewRequest, int fSpyed);

        [PreserveSig]
        IntPtr PostRealloc(IntPtr pActual, int fSpyed);

        [PreserveSig]
        IntPtr PreGetSize(IntPtr pRequest, int fSpyed);

        [PreserveSig]
        UIntPtr PostGetSize(UIntPtr cbActual, int fSpyed);

        [PreserveSig]
        IntPtr PreDidAlloc(IntPtr pRequest, int fSpyed);

        [PreserveSig]
        int PostDidAlloc(IntPtr pRequest, int fSpyed, int fActual);

        [PreserveSig]
        void PreHeapMinimize();

        [PreserveSig]
        void PostHeapMinimize();
    }
}
