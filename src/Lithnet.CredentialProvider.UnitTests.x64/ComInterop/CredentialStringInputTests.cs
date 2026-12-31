using System;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [TestFixture]
    [NonParallelizable]
    [Apartment(ApartmentState.STA)]
    public class CredentialStringInputTests
    {
        private const int SetStringValueSlot = 14;

        private const int MaxStringLength = 32767;

        [TestCase(StringInputTestCredentialProvider.TextKey)]
        [TestCase(StringInputTestCredentialProvider.SecurePasswordKey)]
        [TestCase(StringInputTestCredentialProvider.InsecurePasswordKey)]
        public void NullStringIsAcceptedAsEmpty(string key)
        {
            RunWithCredential((provider, credential, setStringValue) =>
            {
                uint fieldId = provider.Tile.Controls[key].Id;

                int hresult = setStringValue(credential.Value, fieldId, IntPtr.Zero);

                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(GetValue(provider, key), Is.EqualTo(string.Empty));
            });
        }

        [TestCase(StringInputTestCredentialProvider.TextKey)]
        [TestCase(StringInputTestCredentialProvider.SecurePasswordKey)]
        [TestCase(StringInputTestCredentialProvider.InsecurePasswordKey)]
        public void ReadOnlyCallerBufferIsCopiedAndLeftUnchanged(string key)
        {
            const string value = "P@ssw0rd-input";

            RunWithCredential((provider, credential, setStringValue) =>
            {
                uint fieldId = provider.Tile.Controls[key].Id;

                using (GuardedNativeBuffer buffer = GuardedNativeBuffer.CreateReadOnlyString(value))
                {
                    int hresult = setStringValue(credential.Value, fieldId, buffer.Value);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(GetValue(provider, key), Is.EqualTo(value));
                    Assert.That(buffer.ReadString(value.Length), Is.EqualTo(value));
                }
            });
        }

        [TestCase(StringInputTestCredentialProvider.TextKey)]
        [TestCase(StringInputTestCredentialProvider.SecurePasswordKey)]
        [TestCase(StringInputTestCredentialProvider.InsecurePasswordKey)]
        public void StringAtMaximumLengthIsAccepted(string key)
        {
            string value = new string('a', MaxStringLength);

            RunWithCredential((provider, credential, setStringValue) =>
            {
                uint fieldId = provider.Tile.Controls[key].Id;

                using (GuardedNativeBuffer buffer = GuardedNativeBuffer.CreateReadOnlyString(value))
                {
                    int hresult = setStringValue(credential.Value, fieldId, buffer.Value);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(GetValue(provider, key), Is.EqualTo(value));
                }
            });
        }

        [TestCase(StringInputTestCredentialProvider.TextKey)]
        [TestCase(StringInputTestCredentialProvider.SecurePasswordKey)]
        [TestCase(StringInputTestCredentialProvider.InsecurePasswordKey)]
        public void UnterminatedStringIsRejectedWithoutReadingPastTheBuffer(string key)
        {
            RunWithCredential((provider, credential, setStringValue) =>
            {
                uint fieldId = provider.Tile.Controls[key].Id;

                using (GuardedNativeBuffer buffer = GuardedNativeBuffer.CreateReadOnlyUnterminated('a', MaxStringLength + 1))
                {
                    int hresult = setStringValue(credential.Value, fieldId, buffer.Value);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.E_INVALIDARG));
                }
            });
        }

        private static string GetValue(StringInputTestCredentialProvider provider, string key)
        {
            ControlBase control = provider.Tile.Controls[key];

            if (control is TextboxControl textbox)
            {
                return textbox.Text;
            }

            if (control is InsecurePasswordTextboxControl insecurePassword)
            {
                return insecurePassword.Password;
            }

            if (control is SecurePasswordTextboxControl securePassword)
            {
                return SecureStringToString(securePassword.Password);
            }

            throw new InvalidOperationException($"Unexpected control type {control.GetType()}");
        }

        private static string SecureStringToString(SecureString value)
        {
            if (value == null)
            {
                return null;
            }

            IntPtr pointer = Marshal.SecureStringToCoTaskMemUnicode(value);

            try
            {
                return Marshal.PtrToStringUni(pointer, value.Length);
            }
            finally
            {
                Marshal.ZeroFreeCoTaskMemUnicode(pointer);
            }
        }

        private static void RunWithCredential(Action<StringInputTestCredentialProvider, ComInterfacePointer, SetStringValueDelegate> test)
        {
            StringInputTestCredentialProvider provider = new StringInputTestCredentialProvider();
            TestCredentialProviderUserArray users = new TestCredentialProviderUserArray();

            using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
            {
                SetUsageScenarioDelegate setUsageScenario = providerInterface.GetMethod<SetUsageScenarioDelegate>(CredentialProviderAbi.SetUsageScenarioSlot);
                Assert.That(setUsageScenario(providerInterface.Value, (int)UsageScenario.CredUI, 0), Is.EqualTo(CredentialProviderAbi.S_OK));

                using (ComInterfacePointer setUserArrayInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProviderSetUserArray))
                using (ComInterfacePointer userArrayInterface = ComInterfacePointer.Create(users, CredentialProviderAbi.ICredentialProviderUserArray))
                {
                    SetUserArrayDelegate setUserArray = setUserArrayInterface.GetMethod<SetUserArrayDelegate>(CredentialProviderAbi.SetUserArraySlot);
                    Assert.That(setUserArray(setUserArrayInterface.Value, userArrayInterface.Value), Is.EqualTo(CredentialProviderAbi.S_OK));
                }

                GetCredentialCountDelegate getCredentialCount = providerInterface.GetMethod<GetCredentialCountDelegate>(CredentialProviderAbi.GetCredentialCountSlot);
                GetCredentialAtDelegate getCredentialAt = providerInterface.GetMethod<GetCredentialAtDelegate>(CredentialProviderAbi.GetCredentialAtSlot);

                Assert.That(getCredentialCount(providerInterface.Value, out uint count, out uint defaultCredential, out int autoLogonWithDefault), Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(count, Is.EqualTo(1));
                Assert.That(getCredentialAt(providerInterface.Value, 0, out IntPtr credentialPointer), Is.EqualTo(CredentialProviderAbi.S_OK));

                using (ComInterfacePointer credential = ComInterfacePointer.TakeOwnership(credentialPointer))
                {
                    SetStringValueDelegate setStringValue = credential.GetMethod<SetStringValueDelegate>(SetStringValueSlot);
                    test(provider, credential, setStringValue);
                }
            }

            GC.KeepAlive(users);
            GC.KeepAlive(provider);
        }
    }
}
