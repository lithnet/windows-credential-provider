using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Windows.Win32;
using Windows.Win32.System.Com;

namespace Lithnet.CredentialProvider.NativeAot.ActivationHarness
{
    internal static unsafe class Program
    {
        private const int ClassEClassNotAvailable = unchecked((int)0x80040111);
        private const int ClassENoAggregation = unchecked((int)0x80040110);
        private const int ENoInterface = unchecked((int)0x80004002);
        private const int SFalse = 1;
        private const int SOk = 0;
        private const int CredUiUsageScenario = 4;

        private static readonly Guid ClassFactoryInterfaceId = new Guid("00000001-0000-0000-C000-000000000046");
        private static readonly Guid CredentialProviderClassId = new Guid("C83F9DA5-F92E-4B97-87A9-833D49A7CAB8");
        private static readonly Guid CredentialProviderCredential3InterfaceId = new Guid("64A5010E-4363-41F8-9738-19045C20DABC");
        private static readonly Guid CredentialProviderCredentialWithFieldOptionsInterfaceId = new Guid("DBC6FB30-C843-49E3-A645-573E6F39446A");
        private static readonly Guid CredentialProviderInterfaceId = new Guid("D27C3481-5A1C-45B2-8AAA-C20EBBE8229E");
        private static readonly Guid CredentialProviderSetUserArrayInterfaceId = new Guid("095C1484-1C0C-4388-9C6D-500E61BF84BD");
        private static readonly Guid UnknownInterfaceId = new Guid("00000000-0000-0000-C000-000000000046");

        public static int Main(string[] args)
        {
            if (args.Length != 1)
            {
                Console.Error.WriteLine("Pass the path to the published NativeAOT credential provider DLL.");
                return 2;
            }

            try
            {
                int initializeResult = PInvoke.CoInitializeEx(null, COINIT.COINIT_MULTITHREADED);
                Ensure(initializeResult == SOk || initializeResult == SFalse, $"CoInitializeEx returned 0x{initializeResult:X8}.");

                try
                {
                    Run(args[0]);
                    Console.WriteLine("NativeAOT COM invocation passed.");
                    return 0;
                }
                finally
                {
                    PInvoke.CoUninitialize();
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }

        private static void Run(string libraryPath)
        {
            IntPtr library = NativeLibrary.Load(libraryPath);
            IntPtr getClassObjectAddress = NativeLibrary.GetExport(library, "DllGetClassObject");
            IntPtr canUnloadNowAddress = NativeLibrary.GetExport(library, "DllCanUnloadNow");

            delegate* unmanaged[Stdcall]<int> canUnloadNow = (delegate* unmanaged[Stdcall]<int>)canUnloadNowAddress;
            Ensure(canUnloadNow() == SFalse, "DllCanUnloadNow must return S_FALSE.");

            delegate* unmanaged[Stdcall]<Guid*, Guid*, IntPtr*, int> getClassObject = (delegate* unmanaged[Stdcall]<Guid*, Guid*, IntPtr*, int>)getClassObjectAddress;
            VerifyUnknownClass(getClassObject);

            Guid classId = CredentialProviderClassId;
            Guid classFactoryInterfaceId = ClassFactoryInterfaceId;
            IntPtr classFactory = IntPtr.Zero;
            int hresult = getClassObject(&classId, &classFactoryInterfaceId, &classFactory);
            Ensure(hresult == SOk, $"DllGetClassObject returned 0x{hresult:X8}.");
            Ensure(classFactory != IntPtr.Zero, "DllGetClassObject returned a null class factory.");

            try
            {
                VerifyIdentity(classFactory);
                VerifyClassFactoryContract(classFactory);
                IntPtr provider = CreateProvider(classFactory);

                try
                {
                    VerifyProviderInvocation(provider);
                }
                finally
                {
                    Release(provider);
                }
            }
            finally
            {
                Release(classFactory);
            }

            GC.KeepAlive(library);
        }

        private static void VerifyUnknownClass(delegate* unmanaged[Stdcall]<Guid*, Guid*, IntPtr*, int> getClassObject)
        {
            Guid unknownClassId = Guid.NewGuid();
            Guid classFactoryInterfaceId = ClassFactoryInterfaceId;
            IntPtr result = new IntPtr(1);
            int hresult = getClassObject(&unknownClassId, &classFactoryInterfaceId, &result);
            Ensure(hresult == ClassEClassNotAvailable, $"An unknown class returned 0x{hresult:X8}.");
            Ensure(result == IntPtr.Zero, "An unknown class did not clear its output pointer.");
        }

        private static IntPtr CreateProvider(IntPtr classFactory)
        {
            void** vtable = *(void***)classFactory;
            delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, IntPtr*, int> createInstance = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, IntPtr*, int>)vtable[3];
            Guid interfaceId = CredentialProviderInterfaceId;
            IntPtr provider = IntPtr.Zero;
            int hresult = createInstance(classFactory, IntPtr.Zero, &interfaceId, &provider);
            Ensure(hresult == SOk, $"IClassFactory.CreateInstance returned 0x{hresult:X8}.");
            Ensure(provider != IntPtr.Zero, "IClassFactory.CreateInstance returned a null provider.");
            return provider;
        }

        private static void VerifyClassFactoryContract(IntPtr classFactory)
        {
            void** vtable = *(void***)classFactory;
            delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, IntPtr*, int> createInstance = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, Guid*, IntPtr*, int>)vtable[3];
            delegate* unmanaged[Stdcall]<IntPtr, int, int> lockServer = (delegate* unmanaged[Stdcall]<IntPtr, int, int>)vtable[4];

            Guid providerInterfaceId = CredentialProviderInterfaceId;
            IntPtr result = new IntPtr(1);
            int aggregationResult = createInstance(classFactory, new IntPtr(1), &providerInterfaceId, &result);
            Ensure(aggregationResult == ClassENoAggregation, $"Aggregated activation returned 0x{aggregationResult:X8}.");
            Ensure(result == IntPtr.Zero, "Aggregated activation did not clear its output pointer.");

            Guid unknownInterfaceId = Guid.NewGuid();
            result = new IntPtr(1);
            int interfaceResult = createInstance(classFactory, IntPtr.Zero, &unknownInterfaceId, &result);
            Ensure(interfaceResult == ENoInterface, $"Activation for an unknown interface returned 0x{interfaceResult:X8}.");
            Ensure(result == IntPtr.Zero, "Activation for an unknown interface did not clear its output pointer.");

            Ensure(lockServer(classFactory, 1) == SOk, "IClassFactory.LockServer(TRUE) failed.");
            Ensure(lockServer(classFactory, 0) == SOk, "IClassFactory.LockServer(FALSE) failed.");
        }

        private static void VerifySetUsageScenario(IntPtr provider)
        {
            void** vtable = *(void***)provider;
            delegate* unmanaged[Stdcall]<IntPtr, int, uint, int> setUsageScenario = (delegate* unmanaged[Stdcall]<IntPtr, int, uint, int>)vtable[3];
            int hresult = setUsageScenario(provider, CredUiUsageScenario, 0);
            Ensure(hresult == SOk, $"ICredentialProvider.SetUsageScenario returned 0x{hresult:X8}.");
        }

        private static void VerifyProviderInvocation(IntPtr provider)
        {
            VerifySetUsageScenario(provider);

            var user = new CredentialProviderUserCallback("S-1-5-21-1000-1001-1002-1003");
            var userArray = new CredentialProviderUserArrayCallback(user);
            VerifySetUserArray(provider, userArray, user);

            var providerEvents = new CredentialProviderEventsCallback();
            IntPtr providerEventsPointer = (IntPtr)ComInterfaceMarshaller<INativeCredentialProviderEvents>.ConvertToUnmanaged(providerEvents);
            IntPtr adviseContext = new IntPtr(0x1234);

            try
            {
                AdviseProvider(provider, providerEventsPointer, adviseContext);
                uint reloadFieldId = FindField(provider, 3);
                uint emailFieldId = FindField(provider, 4);
                uint bitmapFieldId = FindField(provider, 6);
                IntPtr credential = GetOnlyCredential(provider);

                try
                {
                    IntPtr repeatedCredential = GetOnlyCredential(provider);
                    try
                    {
                        Ensure(HaveSameComIdentity(credential, repeatedCredential), "Repeated credential enumeration returned a different COM identity.");
                    }
                    finally
                    {
                        Release(repeatedCredential);
                    }

                    VerifyTransparentBitmapBuffer(credential, bitmapFieldId);
                    VerifyCredentialEvents(credential, bitmapFieldId);
                    VerifyFieldOptions(credential, emailFieldId, 2);
                    ClickCommandLink(credential, reloadFieldId);
                    Ensure(providerEvents.CredentialsChangedCallCount == 1, "The provider did not invoke CredentialsChanged.");
                    Ensure(providerEvents.LastAdviseContext == adviseContext, "CredentialsChanged returned the wrong advise context.");
                }
                finally
                {
                    Release(credential);
                }

                UnAdviseProvider(provider);
            }
            finally
            {
                Release(providerEventsPointer);
            }

            GC.KeepAlive(providerEvents);
            GC.KeepAlive(userArray);
            GC.KeepAlive(user);
        }

        private static void VerifySetUserArray(IntPtr provider, CredentialProviderUserArrayCallback userArray, CredentialProviderUserCallback user)
        {
            Guid interfaceId = CredentialProviderSetUserArrayInterfaceId;
            int queryResult = QueryInterface(provider, ref interfaceId, out IntPtr setUserArrayInterface);
            Ensure(queryResult == SOk && setUserArrayInterface != IntPtr.Zero, "The provider did not expose ICredentialProviderSetUserArray.");

            IntPtr userArrayPointer = (IntPtr)ComInterfaceMarshaller<INativeCredentialProviderUserArray>.ConvertToUnmanaged(userArray);

            try
            {
                void** vtable = *(void***)setUserArrayInterface;
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int> setUserArray = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)vtable[3];
                int hresult = setUserArray(setUserArrayInterface, userArrayPointer);
                Ensure(hresult == SOk, $"ICredentialProviderSetUserArray.SetUserArray returned 0x{hresult:X8}.");
            }
            finally
            {
                Release(userArrayPointer);
                Release(setUserArrayInterface);
            }

            Ensure(userArray.GetCountCallCount == 1, "SetUserArray did not read the user count once.");
            Ensure(userArray.GetAtCallCount == 1, "SetUserArray did not read the only user once.");
            Ensure(user.GetSidCallCount == 1, "SetUserArray did not copy the direct SID once.");
            Ensure(user.GetStringValueCallCount == 6, "SetUserArray did not copy all six user properties.");
        }

        private static void AdviseProvider(IntPtr provider, IntPtr events, IntPtr adviseContext)
        {
            void** vtable = *(void***)provider;
            delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int> advise = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int>)vtable[5];
            int hresult = advise(provider, events, adviseContext);
            Ensure(hresult == SOk, $"ICredentialProvider.Advise returned 0x{hresult:X8}.");
        }

        private static void UnAdviseProvider(IntPtr provider)
        {
            void** vtable = *(void***)provider;
            delegate* unmanaged[Stdcall]<IntPtr, int> unAdvise = (delegate* unmanaged[Stdcall]<IntPtr, int>)vtable[6];
            int hresult = unAdvise(provider);
            Ensure(hresult == SOk, $"ICredentialProvider.UnAdvise returned 0x{hresult:X8}.");
        }

        private static uint FindField(IntPtr provider, int fieldType)
        {
            void** vtable = *(void***)provider;
            delegate* unmanaged[Stdcall]<IntPtr, uint*, int> getCount = (delegate* unmanaged[Stdcall]<IntPtr, uint*, int>)vtable[7];
            delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int> getAt = (delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)vtable[8];
            uint count = 0;
            int countResult = getCount(provider, &count);
            Ensure(countResult == SOk, $"ICredentialProvider.GetFieldDescriptorCount returned 0x{countResult:X8}.");

            for (uint index = 0; index < count; index++)
            {
                IntPtr descriptorPointer = IntPtr.Zero;
                int getAtResult = getAt(provider, index, &descriptorPointer);
                Ensure(getAtResult == SOk && descriptorPointer != IntPtr.Zero, $"ICredentialProvider.GetFieldDescriptorAt({index}) returned 0x{getAtResult:X8}.");

                try
                {
                    NativeFieldDescriptor descriptor = Marshal.PtrToStructure<NativeFieldDescriptor>(descriptorPointer);
                    if (descriptor.FieldType == fieldType)
                    {
                        return descriptor.FieldId;
                    }
                }
                finally
                {
                    NativeFieldDescriptor descriptor = Marshal.PtrToStructure<NativeFieldDescriptor>(descriptorPointer);
                    if (descriptor.Label != IntPtr.Zero)
                    {
                        Marshal.FreeCoTaskMem(descriptor.Label);
                    }

                    Marshal.FreeCoTaskMem(descriptorPointer);
                }
            }

            throw new InvalidOperationException($"No field with type {fieldType} was returned.");
        }

        private static IntPtr GetOnlyCredential(IntPtr provider)
        {
            void** vtable = *(void***)provider;
            delegate* unmanaged[Stdcall]<IntPtr, uint*, uint*, int*, int> getCount = (delegate* unmanaged[Stdcall]<IntPtr, uint*, uint*, int*, int>)vtable[9];
            uint count = 0;
            uint defaultCredential = 0;
            int autoLogon = 0;
            int countResult = getCount(provider, &count, &defaultCredential, &autoLogon);
            Ensure(countResult == SOk, $"ICredentialProvider.GetCredentialCount returned 0x{countResult:X8}.");
            Ensure(count == 1, $"The sample provider returned {count} credentials instead of one.");

            delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int> getAt = (delegate* unmanaged[Stdcall]<IntPtr, uint, IntPtr*, int>)vtable[10];
            IntPtr credential = IntPtr.Zero;
            int getAtResult = getAt(provider, 0, &credential);
            Ensure(getAtResult == SOk && credential != IntPtr.Zero, $"ICredentialProvider.GetCredentialAt returned 0x{getAtResult:X8}.");
            return credential;
        }

        private static void VerifyCredentialEvents(IntPtr credential, uint bitmapFieldId)
        {
            var events = new CredentialProviderCredentialEventsCallback();
            IntPtr eventsPointer = (IntPtr)ComInterfaceMarshaller<INativeCredentialProviderCredentialEvents3>.ConvertToUnmanaged(events);
            void** vtable = *(void***)credential;

            try
            {
                delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int> advise = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, int>)vtable[3];
                int adviseResult = advise(credential, eventsPointer);
                Ensure(adviseResult == SOk, $"ICredentialProviderCredential.Advise returned 0x{adviseResult:X8}.");

                delegate* unmanaged[Stdcall]<IntPtr, int*, int> setSelected = (delegate* unmanaged[Stdcall]<IntPtr, int*, int>)vtable[5];
                int autoLogon = 0;
                int selectedResult = setSelected(credential, &autoLogon);
                Ensure(selectedResult == SOk, $"ICredentialProviderCredential.SetSelected returned 0x{selectedResult:X8}.");
                Ensure(events.BeginFieldUpdatesCallCount == 1, "The tile did not invoke BeginFieldUpdates.");
                Ensure(events.SetFieldStateCallCount == 1, "The tile did not invoke SetFieldState.");
                Ensure(HaveSameComIdentity(credential, events.LastFieldStateCredential), "SetFieldState did not receive the active credential object.");
                Ensure(events.SetFieldOptionsCallCount == 1, "The tile did not invoke SetFieldOptions.");
                Ensure(HaveSameComIdentity(credential, events.LastFieldOptionsCredential), "SetFieldOptions did not receive the active credential object.");
                Ensure(events.SetFieldBitmapBufferCallCount == 1, "The tile did not invoke SetFieldBitmapBuffer.");
                Ensure(HaveSameComIdentity(credential, events.LastFieldBitmapBufferCredential), "SetFieldBitmapBuffer did not receive the active credential object.");
                Ensure(events.LastBitmapBufferFieldId == bitmapFieldId, "SetFieldBitmapBuffer received the wrong field ID.");
                byte[] bitmapBuffer = events.LastBitmapBuffer;
                Ensure(bitmapBuffer != null && bitmapBuffer.Length >= 26, "SetFieldBitmapBuffer received an invalid image buffer.");
                Ensure(bitmapBuffer[0] == 0x89 && bitmapBuffer[1] == 0x50 && bitmapBuffer[2] == 0x4E && bitmapBuffer[3] == 0x47, "SetFieldBitmapBuffer did not receive PNG data.");
                Ensure(bitmapBuffer[25] == 6, $"SetFieldBitmapBuffer received PNG color type {bitmapBuffer[25]} instead of RGBA.");
                Ensure(events.EndFieldUpdatesCallCount == 1, "The tile did not invoke EndFieldUpdates.");

                delegate* unmanaged[Stdcall]<IntPtr, int> unAdvise = (delegate* unmanaged[Stdcall]<IntPtr, int>)vtable[4];
                int unAdviseResult = unAdvise(credential);
                Ensure(unAdviseResult == SOk, $"ICredentialProviderCredential.UnAdvise returned 0x{unAdviseResult:X8}.");
            }
            finally
            {
                Release(eventsPointer);
            }

            GC.KeepAlive(events);
        }

        private static void VerifyTransparentBitmapBuffer(IntPtr credential, uint fieldId)
        {
            Guid interfaceId = CredentialProviderCredential3InterfaceId;
            int queryResult = QueryInterface(credential, ref interfaceId, out IntPtr credential3);
            Ensure(queryResult == SOk && credential3 != IntPtr.Zero, "The tile did not expose ICredentialProviderCredential3.");

            IntPtr buffer = IntPtr.Zero;

            try
            {
                void** vtable = *(void***)credential3;
                delegate* unmanaged[Stdcall]<IntPtr, uint, uint*, IntPtr*, int> getBitmapBufferValue = (delegate* unmanaged[Stdcall]<IntPtr, uint, uint*, IntPtr*, int>)vtable[21];
                uint size = 0;
                int hresult = getBitmapBufferValue(credential3, fieldId, &size, &buffer);
                Ensure(hresult == SOk, $"ICredentialProviderCredential3.GetBitmapBufferValue returned 0x{hresult:X8}.");
                Ensure(buffer != IntPtr.Zero && size >= 26, "GetBitmapBufferValue returned an invalid image buffer.");

                byte[] header = new byte[26];
                Marshal.Copy(buffer, header, 0, header.Length);
                Ensure(header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47, "GetBitmapBufferValue did not return PNG data.");
                Ensure(header[25] == 6, $"The PNG color type was {header[25]} instead of RGBA.");
            }
            finally
            {
                if (buffer != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(buffer);
                }

                Release(credential3);
            }
        }

        private static void VerifyFieldOptions(IntPtr credential, uint fieldId, int expectedOptions)
        {
            Guid interfaceId = CredentialProviderCredentialWithFieldOptionsInterfaceId;
            int queryResult = QueryInterface(credential, ref interfaceId, out IntPtr fieldOptionsInterface);
            Ensure(queryResult == SOk && fieldOptionsInterface != IntPtr.Zero, "The tile did not expose ICredentialProviderCredentialWithFieldOptions.");

            try
            {
                void** vtable = *(void***)fieldOptionsInterface;
                delegate* unmanaged[Stdcall]<IntPtr, uint, int*, int> getFieldOptions = (delegate* unmanaged[Stdcall]<IntPtr, uint, int*, int>)vtable[3];
                int options = 0;
                int hresult = getFieldOptions(fieldOptionsInterface, fieldId, &options);
                Ensure(hresult == SOk, $"GetFieldOptions returned 0x{hresult:X8}.");
                Ensure(options == expectedOptions, $"GetFieldOptions returned {options} instead of {expectedOptions}.");
            }
            finally
            {
                Release(fieldOptionsInterface);
            }
        }

        private static void ClickCommandLink(IntPtr credential, uint fieldId)
        {
            void** vtable = *(void***)credential;
            delegate* unmanaged[Stdcall]<IntPtr, uint, int> commandLinkClicked = (delegate* unmanaged[Stdcall]<IntPtr, uint, int>)vtable[17];
            int hresult = commandLinkClicked(credential, fieldId);
            Ensure(hresult == SOk, $"ICredentialProviderCredential.CommandLinkClicked returned 0x{hresult:X8}.");
        }

        private static void VerifyIdentity(IntPtr instance)
        {
            Guid unknownInterfaceId = UnknownInterfaceId;
            int firstResult = QueryInterface(instance, ref unknownInterfaceId, out IntPtr firstUnknown);
            Ensure(firstResult == SOk && firstUnknown != IntPtr.Zero, "The class factory did not expose IUnknown.");

            try
            {
                Guid classFactoryInterfaceId = ClassFactoryInterfaceId;
                int secondResult = QueryInterface(firstUnknown, ref classFactoryInterfaceId, out IntPtr secondFactory);
                Ensure(secondResult == SOk && secondFactory != IntPtr.Zero, "IUnknown did not return IClassFactory.");

                try
                {
                    unknownInterfaceId = UnknownInterfaceId;
                    int thirdResult = QueryInterface(secondFactory, ref unknownInterfaceId, out IntPtr secondUnknown);
                    Ensure(thirdResult == SOk && secondUnknown != IntPtr.Zero, "IClassFactory did not return IUnknown.");

                    try
                    {
                        Ensure(firstUnknown == secondUnknown, "The class factory returned different physical IUnknown pointers.");
                    }
                    finally
                    {
                        Release(secondUnknown);
                    }
                }
                finally
                {
                    Release(secondFactory);
                }
            }
            finally
            {
                Release(firstUnknown);
            }
        }

        private static int QueryInterface(IntPtr instance, ref Guid interfaceId, out IntPtr result)
        {
            void** vtable = *(void***)instance;
            delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int> queryInterface = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)vtable[0];
            Guid localInterfaceId = interfaceId;
            IntPtr localResult = IntPtr.Zero;
            int hresult = queryInterface(instance, &localInterfaceId, &localResult);
            result = localResult;
            return hresult;
        }

        private static uint Release(IntPtr instance)
        {
            void** vtable = *(void***)instance;
            delegate* unmanaged[Stdcall]<IntPtr, uint> release = (delegate* unmanaged[Stdcall]<IntPtr, uint>)vtable[2];
            return release(instance);
        }

        private static bool HaveSameComIdentity(IntPtr first, IntPtr second)
        {
            if (first == IntPtr.Zero || second == IntPtr.Zero)
            {
                return false;
            }

            Guid unknownInterfaceId = UnknownInterfaceId;
            int firstResult = QueryInterface(first, ref unknownInterfaceId, out IntPtr firstUnknown);
            int secondResult = QueryInterface(second, ref unknownInterfaceId, out IntPtr secondUnknown);

            try
            {
                return firstResult == SOk && secondResult == SOk && firstUnknown == secondUnknown;
            }
            finally
            {
                if (secondUnknown != IntPtr.Zero)
                {
                    Release(secondUnknown);
                }

                if (firstUnknown != IntPtr.Zero)
                {
                    Release(firstUnknown);
                }
            }
        }

        private static void Ensure(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
