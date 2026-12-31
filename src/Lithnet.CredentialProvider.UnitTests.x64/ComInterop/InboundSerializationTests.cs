using System;
using System.Runtime.InteropServices;
using System.Threading;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [TestFixture]
    [NonParallelizable]
    [Apartment(ApartmentState.STA)]
    public class InboundSerializationTests
    {
        private const uint TestAuthenticationPackage = 0x1234;

        private static readonly Guid TestProviderClassGuid = new Guid("6B3E7C9A-0D4F-4E5A-9C1B-2F8D7A6E5B40");

        [Test]
        public void SetSerializationRetainsDataAfterCallerBufferIsReleased()
        {
            var provider = new AbiTestCredentialProvider();
            byte[] expected = CreatePattern(48, 1);
            IntPtr source = AllocateBuffer(expected);

            try
            {
                using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
                {
                    int hresult = InvokeSetSerialization(providerInterface, source, (uint)expected.Length);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                }
            }
            finally
            {
                FillAndFree(source, expected.Length);
            }

            CredentialSerialization stored = provider.InboundSerialization;

            Assert.That(stored.SerializationData, Is.Not.EqualTo(source));
            Assert.That(stored.SerializationSize, Is.EqualTo((uint)expected.Length));
            Assert.That(stored.AuthenticationPackage, Is.EqualTo(TestAuthenticationPackage));
            Assert.That(stored.ProviderClassGuid, Is.EqualTo(TestProviderClassGuid));
            Assert.That(ReadBuffer(stored), Is.EqualTo(expected));

            GC.KeepAlive(provider);
        }

        [Test]
        public void SetSerializationPassesProviderOwnedCopyToOnSetSerialization()
        {
            var provider = new AbiTestCredentialProvider();
            byte[] expected = CreatePattern(16, 7);
            IntPtr source = AllocateBuffer(expected);

            try
            {
                using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
                {
                    int hresult = InvokeSetSerialization(providerInterface, source, (uint)expected.Length);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                }
            }
            finally
            {
                FillAndFree(source, expected.Length);
            }

            Assert.That(provider.LastSetSerialization.SerializationData, Is.Not.EqualTo(source));
            Assert.That(provider.LastSetSerialization.SerializationData, Is.EqualTo(provider.InboundSerialization.SerializationData));
            Assert.That(ReadBuffer(provider.LastSetSerialization), Is.EqualTo(expected));

            GC.KeepAlive(provider);
        }

        [Test]
        public void SetSerializationReplacesPreviousData()
        {
            var provider = new AbiTestCredentialProvider();
            byte[] first = CreatePattern(32, 10);
            byte[] second = CreatePattern(12, 200);
            IntPtr firstSource = AllocateBuffer(first);
            IntPtr secondSource = AllocateBuffer(second);

            try
            {
                using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
                {
                    Assert.That(InvokeSetSerialization(providerInterface, firstSource, (uint)first.Length), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(InvokeSetSerialization(providerInterface, secondSource, (uint)second.Length), Is.EqualTo(CredentialProviderAbi.S_OK));
                }
            }
            finally
            {
                FillAndFree(firstSource, first.Length);
                FillAndFree(secondSource, second.Length);
            }

            CredentialSerialization stored = provider.InboundSerialization;

            Assert.That(stored.SerializationSize, Is.EqualTo((uint)second.Length));
            Assert.That(ReadBuffer(stored), Is.EqualTo(second));

            GC.KeepAlive(provider);
        }

        [Test]
        public void SetSerializationAcceptsEmptyData()
        {
            var provider = new AbiTestCredentialProvider();

            using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
            {
                int hresult = InvokeSetSerialization(providerInterface, IntPtr.Zero, 0);

                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
            }

            Assert.That(provider.InboundSerialization.SerializationData, Is.EqualTo(IntPtr.Zero));
            Assert.That(provider.InboundSerialization.SerializationSize, Is.EqualTo(0u));
            Assert.That(provider.InboundSerialization.AuthenticationPackage, Is.EqualTo(TestAuthenticationPackage));

            GC.KeepAlive(provider);
        }

        [Test]
        public void SetSerializationRejectsNullDataWithNonZeroSize()
        {
            var provider = new AbiTestCredentialProvider();
            byte[] expected = CreatePattern(8, 50);
            IntPtr source = AllocateBuffer(expected);

            try
            {
                using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
                {
                    Assert.That(InvokeSetSerialization(providerInterface, source, (uint)expected.Length), Is.EqualTo(CredentialProviderAbi.S_OK));

                    int hresult = InvokeSetSerialization(providerInterface, IntPtr.Zero, 16);

                    Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.E_INVALIDARG));
                }
            }
            finally
            {
                FillAndFree(source, expected.Length);
            }

            Assert.That(ReadBuffer(provider.InboundSerialization), Is.EqualTo(expected));

            GC.KeepAlive(provider);
        }

        [Test]
        public void UnAdviseReleasesInboundSerialization()
        {
            var provider = new AbiTestCredentialProvider();
            byte[] expected = CreatePattern(24, 90);
            IntPtr source = AllocateBuffer(expected);

            try
            {
                using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
                {
                    Assert.That(InvokeSetSerialization(providerInterface, source, (uint)expected.Length), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(provider.InboundSerialization.SerializationData, Is.Not.EqualTo(IntPtr.Zero));

                    CredentialUnAdviseDelegate unAdvise = providerInterface.GetMethod<CredentialUnAdviseDelegate>(CredentialProviderAbi.ProviderUnAdviseSlot);

                    Assert.That(unAdvise(providerInterface.Value), Is.EqualTo(CredentialProviderAbi.S_OK));
                }
            }
            finally
            {
                FillAndFree(source, expected.Length);
            }

            Assert.That(provider.InboundSerialization.SerializationData, Is.EqualTo(IntPtr.Zero));
            Assert.That(provider.InboundSerialization.SerializationSize, Is.EqualTo(0u));

            GC.KeepAlive(provider);
        }

        [Test]
        public void UnAdviseReleasesInboundSerializationWhenOnUnloadThrows()
        {
            var provider = new AbiTestCredentialProvider();
            provider.ThrowOnUnload = true;
            byte[] expected = CreatePattern(24, 110);
            IntPtr source = AllocateBuffer(expected);

            try
            {
                using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
                {
                    Assert.That(InvokeSetSerialization(providerInterface, source, (uint)expected.Length), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(provider.InboundSerialization.SerializationData, Is.Not.EqualTo(IntPtr.Zero));

                    CredentialUnAdviseDelegate unAdvise = providerInterface.GetMethod<CredentialUnAdviseDelegate>(CredentialProviderAbi.ProviderUnAdviseSlot);

                    Assert.That(unAdvise(providerInterface.Value), Is.Not.EqualTo(CredentialProviderAbi.S_OK));
                }
            }
            finally
            {
                FillAndFree(source, expected.Length);
            }

            Assert.That(provider.InboundSerialization.SerializationData, Is.EqualTo(IntPtr.Zero));
            Assert.That(provider.InboundSerialization.SerializationSize, Is.EqualTo(0u));

            GC.KeepAlive(provider);
        }

        private static int InvokeSetSerialization(ComInterfacePointer providerInterface, IntPtr data, uint size)
        {
            SetSerializationDelegate setSerialization = providerInterface.GetMethod<SetSerializationDelegate>(CredentialProviderAbi.SetSerializationSlot);

            var serialization = new CredentialSerialization
            {
                AuthenticationPackage = TestAuthenticationPackage,
                ProviderClassGuid = TestProviderClassGuid,
                SerializationSize = size,
                SerializationData = data
            };

            return setSerialization(providerInterface.Value, ref serialization);
        }

        private static byte[] CreatePattern(int length, int seed)
        {
            byte[] data = new byte[length];

            for (int i = 0; i < length; i++)
            {
                data[i] = (byte)(seed + i);
            }

            return data;
        }

        private static IntPtr AllocateBuffer(byte[] data)
        {
            IntPtr buffer = Marshal.AllocCoTaskMem(data.Length);
            Marshal.Copy(data, 0, buffer, data.Length);
            return buffer;
        }

        private static void FillAndFree(IntPtr buffer, int length)
        {
            byte[] fill = new byte[length];

            for (int i = 0; i < length; i++)
            {
                fill[i] = 0xCC;
            }

            Marshal.Copy(fill, 0, buffer, length);
            Marshal.FreeCoTaskMem(buffer);
        }

        private static byte[] ReadBuffer(CredentialSerialization serialization)
        {
            byte[] data = new byte[serialization.SerializationSize];

            if (data.Length > 0)
            {
                Marshal.Copy(serialization.SerializationData, data, 0, data.Length);
            }

            return data;
        }
    }
}
