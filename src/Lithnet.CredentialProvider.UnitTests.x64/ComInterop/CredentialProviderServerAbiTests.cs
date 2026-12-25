using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using Lithnet.CredentialProvider.Interop;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [TestFixture]
    [NonParallelizable]
    [Apartment(ApartmentState.STA)]
    public class CredentialProviderServerAbiTests
    {
        [Test]
        public void ProviderInterfacesHaveOneIUnknownIdentity()
        {
            var provider = new AbiTestServerCredentialProvider();
            IntPtr unknown = Marshal.GetIUnknownForObject(provider);

            try
            {
                AssertInterfacesHaveOneIUnknownIdentity(
                    unknown,
                    CredentialProviderAbi.ICredentialProvider,
                    CredentialProviderAbi.ICredentialProviderSetUserArray);
            }
            finally
            {
                Marshal.Release(unknown);
                GC.KeepAlive(provider);
            }
        }

        [Test]
        public void ProviderSetSerializationPreservesNativeLayoutAndArguments()
        {
            var provider = new AbiTestServerCredentialProvider();
            NativeCredentialSerialization serialization = new NativeCredentialSerialization
            {
                AuthenticationPackage = 0x12345678,
                ProviderClassGuid = new Guid("D95D818C-BB1D-4E8A-891B-5C23DA05F312"),
                SerializationSize = 42,
                SerializationData = new IntPtr(0x1234)
            };

            using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
            {
                SetSerializationDelegate setSerialization = providerInterface.GetMethod<SetSerializationDelegate>(CredentialProviderAbi.SetSerializationSlot);

                int hresult = setSerialization(providerInterface.Value, ref serialization);

                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(provider.InboundSerialization.AuthenticationPackage, Is.EqualTo(0x12345678));
                Assert.That(provider.InboundSerialization.ProviderClassGuid, Is.EqualTo(new Guid("D95D818C-BB1D-4E8A-891B-5C23DA05F312")));
                Assert.That(provider.InboundSerialization.SerializationSize, Is.EqualTo(42));
                Assert.That(provider.InboundSerialization.SerializationData, Is.EqualTo(new IntPtr(0x1234)));
                Assert.That(provider.LastInboundSerialization.AuthenticationPackage, Is.EqualTo(0x12345678));
            }

            GC.KeepAlive(provider);
        }

        [Test]
        public void ProviderAdviseAndUnAdviseUseSlotsFiveAndSix()
        {
            var provider = new AbiTestServerCredentialProvider();

            using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
            {
                ProviderAdviseDelegate advise = providerInterface.GetMethod<ProviderAdviseDelegate>(CredentialProviderAbi.ProviderAdviseSlot);
                CredentialUnAdviseDelegate unAdvise = providerInterface.GetMethod<CredentialUnAdviseDelegate>(CredentialProviderAbi.ProviderUnAdviseSlot);

                int hresult = advise(providerInterface.Value, IntPtr.Zero, new IntPtr(0x5678));

                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(provider.LoadCount, Is.EqualTo(1));

                hresult = unAdvise(providerInterface.Value);

                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(provider.UnloadCount, Is.EqualTo(1));
            }

            GC.KeepAlive(provider);
        }

        [Test]
        public void TileInterfacesHaveOneIUnknownIdentity()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();

            using (ComInterfacePointer credential = CreateCredentialInterface(provider, users))
            {
                AssertInterfacesHaveOneIUnknownIdentity(
                    credential.Value,
                    CredentialProviderAbi.ICredentialProviderCredential,
                    CredentialProviderAbi.ICredentialProviderCredential2,
                    CredentialProviderAbi.ICredentialProviderCredential3,
                    CredentialProviderAbi.ICredentialProviderCredentialWithFieldOptions);
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void RepeatedGetCredentialAtReturnsOneComIdentity()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();
            SetEmptyUserArray(provider, users);

            using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
            {
                GetCredentialCountDelegate getCredentialCount = providerInterface.GetMethod<GetCredentialCountDelegate>(CredentialProviderAbi.GetCredentialCountSlot);
                GetCredentialAtDelegate getCredentialAt = providerInterface.GetMethod<GetCredentialAtDelegate>(CredentialProviderAbi.GetCredentialAtSlot);

                Assert.That(getCredentialCount(providerInterface.Value, out uint count, out uint defaultCredential, out int autoLogonWithDefault), Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(count, Is.EqualTo(1));

                IntPtr firstCredential = IntPtr.Zero;
                IntPtr secondCredential = IntPtr.Zero;
                IntPtr firstUnknown = IntPtr.Zero;
                IntPtr secondUnknown = IntPtr.Zero;

                try
                {
                    Assert.That(getCredentialAt(providerInterface.Value, 0, out firstCredential), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(getCredentialAt(providerInterface.Value, 0, out secondCredential), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(ComMarshal.QueryInterface(firstCredential, CredentialProviderAbi.IUnknown, out firstUnknown), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(ComMarshal.QueryInterface(secondCredential, CredentialProviderAbi.IUnknown, out secondUnknown), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(firstUnknown, Is.Not.EqualTo(IntPtr.Zero));
                    Assert.That(secondUnknown, Is.EqualTo(firstUnknown));
                }
                finally
                {
                    Release(ref secondUnknown);
                    Release(ref firstUnknown);
                    Release(ref secondCredential);
                    Release(ref firstCredential);
                }
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void CredentialAdviseAndUnAdviseUseSlotsThreeAndFour()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();

            using (ComInterfacePointer credential = CreateCredentialInterface(provider, users))
            {
                CredentialAdviseDelegate advise = credential.GetMethod<CredentialAdviseDelegate>(CredentialProviderAbi.CredentialAdviseSlot);
                CredentialUnAdviseDelegate unAdvise = credential.GetMethod<CredentialUnAdviseDelegate>(CredentialProviderAbi.CredentialUnAdviseSlot);

                int hresult = advise(credential.Value, IntPtr.Zero);

                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(provider.Tile.LoadCount, Is.EqualTo(1));

                hresult = unAdvise(credential.Value);

                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(provider.Tile.UnloadCount, Is.EqualTo(1));
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void CredentialValueSlotsNineThroughThirteenPreserveOutputs()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();

            using (ComInterfacePointer credential = CreateCredentialInterface(provider, users))
            {
                GetBitmapValueDelegate getBitmapValue = credential.GetMethod<GetBitmapValueDelegate>(CredentialProviderAbi.GetBitmapValueSlot);
                GetCheckboxValueDelegate getCheckboxValue = credential.GetMethod<GetCheckboxValueDelegate>(CredentialProviderAbi.GetCheckboxValueSlot);
                GetSubmitButtonValueDelegate getSubmitButtonValue = credential.GetMethod<GetSubmitButtonValueDelegate>(CredentialProviderAbi.GetSubmitButtonValueSlot);
                GetComboBoxValueCountDelegate getComboBoxValueCount = credential.GetMethod<GetComboBoxValueCountDelegate>(CredentialProviderAbi.GetComboBoxValueCountSlot);
                GetComboBoxValueAtDelegate getComboBoxValueAt = credential.GetMethod<GetComboBoxValueAtDelegate>(CredentialProviderAbi.GetComboBoxValueAtSlot);

                IntPtr bitmap = IntPtr.Zero;

                using (Bitmap sourceBitmap = new Bitmap(1, 1))
                {
                    sourceBitmap.SetPixel(0, 0, Color.Red);
                    provider.Logo.Bitmap = sourceBitmap;

                    try
                    {
                        Assert.That(getBitmapValue(credential.Value, provider.Logo.Id, out bitmap), Is.EqualTo(CredentialProviderAbi.S_OK));
                        Assert.That(bitmap, Is.Not.EqualTo(IntPtr.Zero));
                    }
                    finally
                    {
                        if (bitmap != IntPtr.Zero)
                        {
                            PInvoke.DeleteObject(bitmap);
                            bitmap = IntPtr.Zero;
                        }
                    }
                }

                Assert.That(getBitmapValue(credential.Value, uint.MaxValue, out bitmap), Is.EqualTo(CredentialProviderAbi.E_FAIL));
                Assert.That(bitmap, Is.EqualTo(IntPtr.Zero));

                IntPtr checkboxLabel = IntPtr.Zero;
                IntPtr comboItem = IntPtr.Zero;

                try
                {
                    int hresult = getCheckboxValue(credential.Value, provider.Checkbox.Id, out int isChecked, out checkboxLabel);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(isChecked, Is.EqualTo(1));
                    Assert.That(Marshal.PtrToStringUni(checkboxLabel), Is.EqualTo("Remember"));

                    hresult = getSubmitButtonValue(credential.Value, provider.SubmitButton.Id, out uint adjacentTo);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(adjacentTo, Is.EqualTo(provider.Textbox.Id));

                    hresult = getComboBoxValueCount(credential.Value, provider.Combobox.Id, out uint itemCount, out uint selectedItem);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(itemCount, Is.EqualTo(2));
                    Assert.That(selectedItem, Is.EqualTo(1));

                    hresult = getComboBoxValueAt(credential.Value, provider.Combobox.Id, 1, out comboItem);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(Marshal.PtrToStringUni(comboItem), Is.EqualTo("Second"));
                }
                finally
                {
                    FreeCoTaskMem(ref comboItem);
                    FreeCoTaskMem(ref checkboxLabel);
                }
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void CredentialMutationSlotsFourteenThroughSeventeenPreserveArguments()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();

            using (ComInterfacePointer credential = CreateCredentialInterface(provider, users))
            {
                SetStringValueDelegate setStringValue = credential.GetMethod<SetStringValueDelegate>(CredentialProviderAbi.SetStringValueSlot);
                SetCheckboxValueDelegate setCheckboxValue = credential.GetMethod<SetCheckboxValueDelegate>(CredentialProviderAbi.SetCheckboxValueSlot);
                SetComboBoxSelectedValueDelegate setComboBoxSelectedValue = credential.GetMethod<SetComboBoxSelectedValueDelegate>(CredentialProviderAbi.SetComboBoxSelectedValueSlot);
                CommandLinkClickedDelegate commandLinkClicked = credential.GetMethod<CommandLinkClickedDelegate>(CredentialProviderAbi.CommandLinkClickedSlot);
                IntPtr text = Marshal.StringToCoTaskMemUni("Updated text");

                try
                {
                    Assert.That(setStringValue(credential.Value, provider.Textbox.Id, text), Is.EqualTo(CredentialProviderAbi.S_OK));
                }
                finally
                {
                    Marshal.FreeCoTaskMem(text);
                }

                Assert.That(setCheckboxValue(credential.Value, provider.Checkbox.Id, 0), Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(setComboBoxSelectedValue(credential.Value, provider.Combobox.Id, 0), Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(commandLinkClicked(credential.Value, provider.CommandLink.Id), Is.EqualTo(CredentialProviderAbi.S_OK));

                Assert.That(provider.Tile.Controls.GetControl<TextboxControl>("textbox").Text, Is.EqualTo("Updated text"));
                Assert.That(provider.Tile.Controls.GetControl<CheckboxControl>("checkbox").IsChecked, Is.False);
                Assert.That(provider.Tile.Controls.GetControl<ComboboxControl>("combobox").SelectedItemIndex, Is.EqualTo(0));
                Assert.That(provider.CommandClickCount, Is.EqualTo(1));
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void CredentialSerializationAndReportSlotsPreserveNativeOutputs()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();

            using (ComInterfacePointer credential = CreateCredentialInterface(provider, users))
            {
                GetSerializationDelegate getSerialization = credential.GetMethod<GetSerializationDelegate>(CredentialProviderAbi.GetSerializationSlot);
                ReportResultDelegate reportResult = credential.GetMethod<ReportResultDelegate>(CredentialProviderAbi.ReportResultSlot);
                IntPtr serializationStatusText = IntPtr.Zero;
                IntPtr reportStatusText = IntPtr.Zero;

                try
                {
                    int hresult = getSerialization(credential.Value, out int response, out NativeCredentialSerialization serialization, out serializationStatusText, out int statusIcon);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_FALSE));
                    Assert.That(response, Is.EqualTo(CredentialProviderAbi.ReturnNoCredentialFinishedSerializationResponse));
                    Assert.That(serialization.AuthenticationPackage, Is.EqualTo(0x11223344));
                    Assert.That(serialization.ProviderClassGuid, Is.EqualTo(new Guid("A07CB080-87E6-44BA-9135-A15985983122")));
                    Assert.That(serialization.SerializationSize, Is.EqualTo(0));
                    Assert.That(serialization.SerializationData, Is.EqualTo(IntPtr.Zero));
                    Assert.That(Marshal.PtrToStringUni(serializationStatusText), Is.EqualTo("ABI serialization"));
                    Assert.That(statusIcon, Is.EqualTo(CredentialProviderAbi.WarningStatusIcon));

                    hresult = reportResult(credential.Value, 0x10203040, 0x50607080, out reportStatusText, out statusIcon);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(Marshal.PtrToStringUni(reportStatusText), Is.EqualTo("ABI report"));
                    Assert.That(statusIcon, Is.EqualTo(CredentialProviderAbi.WarningStatusIcon));
                    Assert.That(provider.Tile.LastReportedStatus, Is.EqualTo(0x10203040));
                    Assert.That(provider.Tile.LastReportedSubstatus, Is.EqualTo(0x50607080));
                }
                finally
                {
                    FreeCoTaskMem(ref reportStatusText);
                    FreeCoTaskMem(ref serializationStatusText);
                }
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void CredentialV3BitmapBufferUsesSlotTwentyOne()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();
            using (Bitmap bitmap = new Bitmap(1, 1))
            {
                bitmap.SetPixel(0, 0, Color.FromArgb(127, 10, 20, 30));
                provider.Logo.Bitmap = bitmap;

                using (ComInterfacePointer credential = CreateCredentialInterface(provider, users))
                {
                    IntPtr credential3Pointer = IntPtr.Zero;

                    try
                    {
                        Assert.That(ComMarshal.QueryInterface(credential.Value, CredentialProviderAbi.ICredentialProviderCredential3, out credential3Pointer), Is.EqualTo(CredentialProviderAbi.S_OK));

                        using (ComInterfacePointer credential3 = ComInterfacePointer.TakeOwnership(credential3Pointer))
                        {
                            credential3Pointer = IntPtr.Zero;
                            GetBitmapBufferValueDelegate getBitmapBufferValue = credential3.GetMethod<GetBitmapBufferValueDelegate>(CredentialProviderAbi.GetBitmapBufferValueSlot);
                            IntPtr buffer = IntPtr.Zero;

                            try
                            {
                                int hresult = getBitmapBufferValue(credential3.Value, provider.Logo.Id, out uint bufferSize, out buffer);

                                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                                Assert.That(bufferSize, Is.GreaterThanOrEqualTo(8));
                                Assert.That(buffer, Is.Not.EqualTo(IntPtr.Zero));

                                byte[] signature = new byte[8];
                                Marshal.Copy(buffer, signature, 0, signature.Length);
                                Assert.That(signature, Is.EqualTo(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }));

                                FreeCoTaskMem(ref buffer);

                                hresult = getBitmapBufferValue(credential3.Value, uint.MaxValue, out bufferSize, out buffer);

                                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.E_FAIL));
                                Assert.That(bufferSize, Is.EqualTo(0));
                                Assert.That(buffer, Is.EqualTo(IntPtr.Zero));
                            }
                            finally
                            {
                                FreeCoTaskMem(ref buffer);
                            }
                        }
                    }
                    finally
                    {
                        Release(ref credential3Pointer);
                    }
                }
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void CredentialFieldOptionsUsesItsIndependentSlotThree()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();

            using (ComInterfacePointer credential = CreateCredentialInterface(provider, users))
            {
                IntPtr fieldOptionsPointer = IntPtr.Zero;

                try
                {
                    Assert.That(ComMarshal.QueryInterface(credential.Value, CredentialProviderAbi.ICredentialProviderCredentialWithFieldOptions, out fieldOptionsPointer), Is.EqualTo(CredentialProviderAbi.S_OK));

                    using (ComInterfacePointer fieldOptions = ComInterfacePointer.TakeOwnership(fieldOptionsPointer))
                    {
                        fieldOptionsPointer = IntPtr.Zero;
                        GetFieldOptionsDelegate getFieldOptions = fieldOptions.GetMethod<GetFieldOptionsDelegate>(CredentialProviderAbi.GetFieldOptionsSlot);

                        Assert.That(getFieldOptions(fieldOptions.Value, provider.Textbox.Id, out int options), Is.EqualTo(CredentialProviderAbi.S_OK));
                        Assert.That(options, Is.EqualTo(CredentialProviderAbi.EmailFieldOption));

                        Assert.That(getFieldOptions(fieldOptions.Value, uint.MaxValue, out options), Is.EqualTo(CredentialProviderAbi.E_FAIL));
                        Assert.That(options, Is.EqualTo(0));
                    }
                }
                finally
                {
                    Release(ref fieldOptionsPointer);
                }
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void CredentialFailurePathsInitializeAllOutputValues()
        {
            var provider = new AbiTestServerCredentialProvider();
            var users = new TestCredentialProviderUserArray();

            using (ComInterfacePointer credential = CreateCredentialInterface(provider, users))
            {
                GetFieldStateDelegate getFieldState = credential.GetMethod<GetFieldStateDelegate>(CredentialProviderAbi.GetFieldStateSlot);
                GetStringValueDelegate getStringValue = credential.GetMethod<GetStringValueDelegate>(CredentialProviderAbi.GetStringValueSlot);
                GetCheckboxValueDelegate getCheckboxValue = credential.GetMethod<GetCheckboxValueDelegate>(CredentialProviderAbi.GetCheckboxValueSlot);
                GetSubmitButtonValueDelegate getSubmitButtonValue = credential.GetMethod<GetSubmitButtonValueDelegate>(CredentialProviderAbi.GetSubmitButtonValueSlot);
                GetComboBoxValueCountDelegate getComboBoxValueCount = credential.GetMethod<GetComboBoxValueCountDelegate>(CredentialProviderAbi.GetComboBoxValueCountSlot);
                GetComboBoxValueAtDelegate getComboBoxValueAt = credential.GetMethod<GetComboBoxValueAtDelegate>(CredentialProviderAbi.GetComboBoxValueAtSlot);

                Assert.That(getFieldState(credential.Value, uint.MaxValue, out int fieldState, out int interactiveState), Is.EqualTo(CredentialProviderAbi.E_FAIL));
                Assert.That(fieldState, Is.EqualTo(0));
                Assert.That(interactiveState, Is.EqualTo(0));

                Assert.That(getStringValue(credential.Value, uint.MaxValue, out IntPtr stringValue), Is.EqualTo(CredentialProviderAbi.E_FAIL));
                Assert.That(stringValue, Is.EqualTo(IntPtr.Zero));

                Assert.That(getCheckboxValue(credential.Value, uint.MaxValue, out int isChecked, out IntPtr checkboxLabel), Is.EqualTo(CredentialProviderAbi.E_FAIL));
                Assert.That(isChecked, Is.EqualTo(0));
                Assert.That(checkboxLabel, Is.EqualTo(IntPtr.Zero));

                Assert.That(getSubmitButtonValue(credential.Value, uint.MaxValue, out uint adjacentTo), Is.EqualTo(CredentialProviderAbi.E_FAIL));
                Assert.That(adjacentTo, Is.EqualTo(0));

                Assert.That(getComboBoxValueCount(credential.Value, uint.MaxValue, out uint itemCount, out uint selectedItem), Is.EqualTo(CredentialProviderAbi.E_FAIL));
                Assert.That(itemCount, Is.EqualTo(0));
                Assert.That(selectedItem, Is.EqualTo(0));

                Assert.That(getComboBoxValueAt(credential.Value, uint.MaxValue, uint.MaxValue, out IntPtr item), Is.EqualTo(CredentialProviderAbi.E_FAIL));
                Assert.That(item, Is.EqualTo(IntPtr.Zero));
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }

        [Test]
        public void CredentialSerializationDeclarationMatchesWindowsSdkSize()
        {
            int expectedSize = IntPtr.Size == 4 ? 28 : 32;

            Assert.That(Marshal.SizeOf<NativeCredentialSerialization>(), Is.EqualTo(expectedSize));
        }

        private static void AssertInterfacesHaveOneIUnknownIdentity(IntPtr source, params Guid[] interfaceIds)
        {
            IntPtr expectedUnknown = IntPtr.Zero;

            try
            {
                Assert.That(ComMarshal.QueryInterface(source, CredentialProviderAbi.IUnknown, out expectedUnknown), Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(expectedUnknown, Is.Not.EqualTo(IntPtr.Zero));

                foreach (Guid interfaceId in interfaceIds)
                {
                    IntPtr interfacePointer = IntPtr.Zero;
                    IntPtr interfaceUnknown = IntPtr.Zero;

                    try
                    {
                        Assert.That(ComMarshal.QueryInterface(source, interfaceId, out interfacePointer), Is.EqualTo(CredentialProviderAbi.S_OK));
                        Assert.That(interfacePointer, Is.Not.EqualTo(IntPtr.Zero));
                        Assert.That(ComMarshal.QueryInterface(interfacePointer, CredentialProviderAbi.IUnknown, out interfaceUnknown), Is.EqualTo(CredentialProviderAbi.S_OK));
                        Assert.That(interfaceUnknown, Is.EqualTo(expectedUnknown));
                    }
                    finally
                    {
                        Release(ref interfaceUnknown);
                        Release(ref interfacePointer);
                    }
                }
            }
            finally
            {
                Release(ref expectedUnknown);
            }
        }

        private static void SetEmptyUserArray(AbiTestServerCredentialProvider provider, TestCredentialProviderUserArray users)
        {
            using (ComInterfacePointer setUserArrayInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProviderSetUserArray))
            using (ComInterfacePointer userArrayInterface = ComInterfacePointer.Create(users, CredentialProviderAbi.ICredentialProviderUserArray))
            {
                SetUserArrayDelegate setUserArray = setUserArrayInterface.GetMethod<SetUserArrayDelegate>(CredentialProviderAbi.SetUserArraySlot);

                Assert.That(setUserArray(setUserArrayInterface.Value, userArrayInterface.Value), Is.EqualTo(CredentialProviderAbi.S_OK));
            }
        }

        private static ComInterfacePointer CreateCredentialInterface(AbiTestServerCredentialProvider provider, TestCredentialProviderUserArray users)
        {
            SetEmptyUserArray(provider, users);

            using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
            {
                GetCredentialCountDelegate getCredentialCount = providerInterface.GetMethod<GetCredentialCountDelegate>(CredentialProviderAbi.GetCredentialCountSlot);
                GetCredentialAtDelegate getCredentialAt = providerInterface.GetMethod<GetCredentialAtDelegate>(CredentialProviderAbi.GetCredentialAtSlot);

                Assert.That(getCredentialCount(providerInterface.Value, out uint count, out uint defaultCredential, out int autoLogonWithDefault), Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(count, Is.EqualTo(1));

                IntPtr credential = IntPtr.Zero;

                try
                {
                    Assert.That(getCredentialAt(providerInterface.Value, 0, out credential), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(credential, Is.Not.EqualTo(IntPtr.Zero));

                    ComInterfacePointer result = ComInterfacePointer.TakeOwnership(credential);
                    credential = IntPtr.Zero;
                    return result;
                }
                finally
                {
                    Release(ref credential);
                }
            }
        }

        private static void FreeCoTaskMem(ref IntPtr value)
        {
            if (value != IntPtr.Zero)
            {
                Marshal.FreeCoTaskMem(value);
                value = IntPtr.Zero;
            }
        }

        private static void Release(ref IntPtr value)
        {
            if (value != IntPtr.Zero)
            {
                Marshal.Release(value);
                value = IntPtr.Zero;
            }
        }
    }
}