#if NET8_0_OR_GREATER
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.Marshalling;
using Lithnet.CredentialProvider.Interop;
using Lithnet.CredentialProvider.NativeAot;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [TestFixture]
    public unsafe class NativeCredentialProviderUserSnapshotTests
    {
        [Test]
        public void NativeReaderRejectsNullUserArray()
        {
            var reader = new NativeCredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);

            int hresult = reader.Read(IntPtr.Zero, out IReadOnlyList<CredentialProviderUser> snapshots);

            Assert.That(hresult, Is.EqualTo(HRESULT.E_POINTER));
            Assert.That(snapshots, Is.Empty);
        }

        [Test]
        public void NativeReaderReturnsSFalseWhenGetCountFails()
        {
            var users = new NativeTestCredentialProviderUserArray(CreateNativeUser("before"))
            {
                GetCountResult = CredentialProviderAbi.E_FAIL
            };
            IntPtr userArray = (IntPtr)ComInterfaceMarshaller<INativeTestCredentialProviderUserArray>.ConvertToUnmanaged(users);

            try
            {
                var reader = new NativeCredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);
                int hresult = reader.Read(userArray, out IReadOnlyList<CredentialProviderUser> snapshots);

                Assert.That(hresult, Is.EqualTo(HRESULT.S_FALSE));
                Assert.That(snapshots, Is.Empty);
                Assert.That(users.GetAtCallCount, Is.EqualTo(0));
            }
            finally
            {
                ComPointer.Release(userArray);
            }
        }

        [Test]
        public void NativeReaderSkipsUserWhenGetAtFails()
        {
            var users = new NativeTestCredentialProviderUserArray(CreateNativeUser("before"))
            {
                GetAtResult = CredentialProviderAbi.E_FAIL
            };
            IntPtr userArray = (IntPtr)ComInterfaceMarshaller<INativeTestCredentialProviderUserArray>.ConvertToUnmanaged(users);

            try
            {
                var reader = new NativeCredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);
                int hresult = reader.Read(userArray, out IReadOnlyList<CredentialProviderUser> snapshots);

                Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(snapshots, Is.Empty);
                Assert.That(users.GetAtCallCount, Is.EqualTo(1));
            }
            finally
            {
                ComPointer.Release(userArray);
            }
        }

        [Test]
        public void NativeReaderCapturesSameValuesAsManagedReader()
        {
            TestCredentialProviderUser managedSource = CreateManagedUser("before");
            NativeTestCredentialProviderUser nativeSource = CreateNativeUser("before");
            var managedReader = new CredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);
            Assert.That(managedReader.Read(new TestCredentialProviderUserArray(managedSource), out IReadOnlyList<CredentialProviderUser> managedSnapshots), Is.EqualTo(CredentialProviderAbi.S_OK));

            CredentialProviderUser nativeSnapshot = ReadNativeSnapshot(new NativeTestCredentialProviderUserArray(nativeSource));

            AssertSnapshotsEqual(managedSnapshots[0], nativeSnapshot);
            AssertSnapshot(nativeSnapshot, "before");
            Assert.That(nativeSource.GetSidCallCount, Is.EqualTo(1));
            Assert.That(nativeSource.GetStringValueCallCount, Is.EqualTo(6));
        }

        [Test]
        public void NativeSnapshotDoesNotChangeWhenSourceChanges()
        {
            NativeTestCredentialProviderUser source = CreateNativeUser("before");
            CredentialProviderUser snapshot = ReadNativeSnapshot(new NativeTestCredentialProviderUserArray(source));

            SetUserValues(source, "after");

            AssertSnapshot(snapshot, "before");
            Assert.That(source.GetSidCallCount, Is.EqualTo(1));
            Assert.That(source.GetStringValueCallCount, Is.EqualTo(6));
        }

        [Test]
        public void NativeSnapshotKeepsMissingAndFailedPropertiesNull()
        {
            NativeTestCredentialProviderUser source = CreateNativeUser("before");
            source.DisplayName = null;
            source.FailedPropertyFormatId = PropertyKeys.PKEY_Identity_ProviderID.FormatID;

            CredentialProviderUser snapshot = ReadNativeSnapshot(new NativeTestCredentialProviderUserArray(source));
            source.DisplayName = "after-display";
            source.ProviderId = "after-provider";

            Assert.That(snapshot.DisplayName, Is.Null);
            Assert.That(snapshot.ProviderID, Is.Null);
            Assert.That(source.GetStringValueCallCount, Is.EqualTo(6));
        }

        [Test]
        public void NativeSetUserArrayReplacesSnapshotBeforeEnumeration()
        {
            var provider = new AbiTestCredentialProvider();
            var adapter = new CredentialProviderAdapter(provider);

            Assert.That(SetNativeUsers(adapter, new NativeTestCredentialProviderUserArray(CreateNativeUser("first"))), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(SetNativeUsers(adapter, new NativeTestCredentialProviderUserArray(CreateNativeUser("second"))), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(((ICredentialProvider)provider).GetCredentialCount(out uint count, out uint defaultCredential, out int autoLogonWithDefault), Is.EqualTo(CredentialProviderAbi.S_OK));

            Assert.That(count, Is.EqualTo(1));
            Assert.That(provider.SuppliedUsers, Has.Count.EqualTo(1));
            AssertSnapshot(provider.SuppliedUsers[0], "second");
        }

        [Test]
        public void NativeSetUserArrayKeepsPriorSnapshotWhenLaterReadFails()
        {
            var provider = new AbiTestCredentialProvider();
            var adapter = new CredentialProviderAdapter(provider);
            var failedUsers = new NativeTestCredentialProviderUserArray(CreateNativeUser("failed"))
            {
                GetCountResult = CredentialProviderAbi.E_FAIL
            };

            Assert.That(SetNativeUsers(adapter, new NativeTestCredentialProviderUserArray(CreateNativeUser("first"))), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(SetNativeUsers(adapter, failedUsers), Is.EqualTo(HRESULT.S_FALSE));
            Assert.That(((ICredentialProvider)provider).GetCredentialCount(out uint count, out uint defaultCredential, out int autoLogonWithDefault), Is.EqualTo(CredentialProviderAbi.S_OK));

            Assert.That(provider.SuppliedUsers, Has.Count.EqualTo(1));
            AssertSnapshot(provider.SuppliedUsers[0], "first");
        }

        private static TestCredentialProviderUser CreateManagedUser(string prefix)
        {
            return new TestCredentialProviderUser(
                $"{prefix}-direct-sid",
                $"{prefix}-qualified-name",
                $"{prefix}-primary-sid",
                $"{prefix}-user-name",
                $"{prefix}-display-name",
                $"{prefix}-logon-status",
                $"{prefix}-provider-id");
        }

        private static NativeTestCredentialProviderUser CreateNativeUser(string prefix)
        {
            return new NativeTestCredentialProviderUser(
                $"{prefix}-direct-sid",
                $"{prefix}-qualified-name",
                $"{prefix}-primary-sid",
                $"{prefix}-user-name",
                $"{prefix}-display-name",
                $"{prefix}-logon-status",
                $"{prefix}-provider-id");
        }

        private static CredentialProviderUser ReadNativeSnapshot(NativeTestCredentialProviderUserArray users)
        {
            IntPtr userArray = (IntPtr)ComInterfaceMarshaller<INativeTestCredentialProviderUserArray>.ConvertToUnmanaged(users);

            try
            {
                var reader = new NativeCredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);
                Assert.That(reader.Read(userArray, out IReadOnlyList<CredentialProviderUser> snapshots), Is.EqualTo(CredentialProviderAbi.S_OK));
                Assert.That(snapshots, Has.Count.EqualTo(1));
                Assert.That(users.GetCountCallCount, Is.EqualTo(1));
                Assert.That(users.GetAtCallCount, Is.EqualTo(1));
                return snapshots[0];
            }
            finally
            {
                ComPointer.Release(userArray);
            }
        }

        private static int SetNativeUsers(CredentialProviderAdapter adapter, NativeTestCredentialProviderUserArray users)
        {
            IntPtr userArray = (IntPtr)ComInterfaceMarshaller<INativeTestCredentialProviderUserArray>.ConvertToUnmanaged(users);

            try
            {
                return adapter.SetUserArray(userArray);
            }
            finally
            {
                ComPointer.Release(userArray);
            }
        }

        private static void SetUserValues(NativeTestCredentialProviderUser user, string prefix)
        {
            user.DirectSid = $"{prefix}-direct-sid";
            user.QualifiedUserName = $"{prefix}-qualified-name";
            user.Sid = $"{prefix}-primary-sid";
            user.UserName = $"{prefix}-user-name";
            user.DisplayName = $"{prefix}-display-name";
            user.LogonStatus = $"{prefix}-logon-status";
            user.ProviderId = $"{prefix}-provider-id";
        }

        private static void AssertSnapshotsEqual(CredentialProviderUser expected, CredentialProviderUser actual)
        {
            Assert.That(expected.GetSid(out string expectedDirectSid), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(actual.GetSid(out string actualDirectSid), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(actualDirectSid, Is.EqualTo(expectedDirectSid));
            Assert.That(actual.QualifiedUserName, Is.EqualTo(expected.QualifiedUserName));
            Assert.That(actual.Sid, Is.EqualTo(expected.Sid));
            Assert.That(actual.UserName, Is.EqualTo(expected.UserName));
            Assert.That(actual.DisplayName, Is.EqualTo(expected.DisplayName));
            Assert.That(actual.LogonStatus, Is.EqualTo(expected.LogonStatus));
            Assert.That(actual.ProviderID, Is.EqualTo(expected.ProviderID));
        }

        private static void AssertSnapshot(CredentialProviderUser user, string prefix)
        {
            Assert.That(user.GetSid(out string directSid), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(directSid, Is.EqualTo($"{prefix}-direct-sid"));
            Assert.That(user.QualifiedUserName, Is.EqualTo($"{prefix}-qualified-name"));
            Assert.That(user.Sid, Is.EqualTo($"{prefix}-primary-sid"));
            Assert.That(user.UserName, Is.EqualTo($"{prefix}-user-name"));
            Assert.That(user.DisplayName, Is.EqualTo($"{prefix}-display-name"));
            Assert.That(user.LogonStatus, Is.EqualTo($"{prefix}-logon-status"));
            Assert.That(user.ProviderID, Is.EqualTo($"{prefix}-provider-id"));
        }
    }
}
#endif
