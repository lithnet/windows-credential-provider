using System;
using System.Threading;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [TestFixture]
    [NonParallelizable]
    [Apartment(ApartmentState.STA)]
    public class ProviderAdviseReferenceTests
    {
        [Test]
        public void AdviseThenUnAdviseReleasesEveryProviderEventsReference()
        {
            using (RawCredentialProviderEvents events = new RawCredentialProviderEvents())
            {
                AbiTestCredentialProvider provider = new AbiTestCredentialProvider();

                using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
                {
                    ProviderAdviseDelegate advise = providerInterface.GetMethod<ProviderAdviseDelegate>(CredentialProviderAbi.ProviderAdviseSlot);
                    CredentialUnAdviseDelegate unAdvise = providerInterface.GetMethod<CredentialUnAdviseDelegate>(CredentialProviderAbi.ProviderUnAdviseSlot);

                    Assert.That(advise(providerInterface.Value, events.Interface, new IntPtr(0x1234)), Is.EqualTo(CredentialProviderAbi.S_OK));
                    CollectComWrappers();
                    Assert.That(events.CurrentReferenceCount, Is.GreaterThan(1), "The provider must keep the events object alive while it is advised.");

                    Assert.That(unAdvise(providerInterface.Value), Is.EqualTo(CredentialProviderAbi.S_OK));
                }

                GC.KeepAlive(provider);
                CollectComWrappers();

                Assert.That(events.CurrentReferenceCount, Is.EqualTo(1));
            }
        }

        [Test]
        public void RepeatedAdviseDoesNotAccumulateProviderEventsReferences()
        {
            using (RawCredentialProviderEvents events = new RawCredentialProviderEvents())
            {
                AbiTestCredentialProvider provider = new AbiTestCredentialProvider();

                using (ComInterfacePointer providerInterface = ComInterfacePointer.Create(provider, CredentialProviderAbi.ICredentialProvider))
                {
                    ProviderAdviseDelegate advise = providerInterface.GetMethod<ProviderAdviseDelegate>(CredentialProviderAbi.ProviderAdviseSlot);
                    CredentialUnAdviseDelegate unAdvise = providerInterface.GetMethod<CredentialUnAdviseDelegate>(CredentialProviderAbi.ProviderUnAdviseSlot);

                    Assert.That(advise(providerInterface.Value, events.Interface, IntPtr.Zero), Is.EqualTo(CredentialProviderAbi.S_OK));
                    int afterFirstAdvise = events.CurrentReferenceCount;

                    Assert.That(advise(providerInterface.Value, events.Interface, IntPtr.Zero), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(events.CurrentReferenceCount, Is.LessThanOrEqualTo(afterFirstAdvise));

                    Assert.That(unAdvise(providerInterface.Value), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(advise(providerInterface.Value, events.Interface, IntPtr.Zero), Is.EqualTo(CredentialProviderAbi.S_OK));
                    Assert.That(unAdvise(providerInterface.Value), Is.EqualTo(CredentialProviderAbi.S_OK));
                }

                GC.KeepAlive(provider);
                CollectComWrappers();

                Assert.That(events.CurrentReferenceCount, Is.EqualTo(1));
            }
        }

        private static void CollectComWrappers()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
    }
}
