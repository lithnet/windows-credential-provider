using System.Collections.Generic;
using Lithnet.CredentialProvider.Interop;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [TestFixture]
    public class CredentialProviderUserSnapshotTests
    {
        [Test]
        public void ManagedReaderRejectsNullUserArray()
        {
            var reader = new CredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);

            int hresult = reader.Read(null, out IReadOnlyList<CredentialProviderUser> snapshots);

            Assert.That(hresult, Is.EqualTo(HRESULT.E_POINTER));
            Assert.That(snapshots, Is.Empty);
        }

        [Test]
        public void ManagedReaderReturnsSFalseWhenGetCountFails()
        {
            var users = new TestCredentialProviderUserArray(CreateUser("before"))
            {
                GetCountResult = CredentialProviderAbi.E_FAIL
            };
            var reader = new CredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);

            int hresult = reader.Read(users, out IReadOnlyList<CredentialProviderUser> snapshots);

            Assert.That(hresult, Is.EqualTo(HRESULT.S_FALSE));
            Assert.That(snapshots, Is.Empty);
            Assert.That(users.GetAtCallCount, Is.EqualTo(0));
        }

        [Test]
        public void ManagedReaderSkipsUserWhenGetAtFails()
        {
            var users = new TestCredentialProviderUserArray(CreateUser("before"))
            {
                GetAtResult = CredentialProviderAbi.E_FAIL
            };
            var reader = new CredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);

            int hresult = reader.Read(users, out IReadOnlyList<CredentialProviderUser> snapshots);

            Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(snapshots, Is.Empty);
            Assert.That(users.GetAtCallCount, Is.EqualTo(1));
        }

        [Test]
        public void ManagedReaderCapturesAllUserValuesImmediately()
        {
            TestCredentialProviderUser source = CreateUser("before");
            var users = new TestCredentialProviderUserArray(source);
            var reader = new CredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);

            int hresult = reader.Read(users, out IReadOnlyList<CredentialProviderUser> snapshots);

            Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(users.GetCountCallCount, Is.EqualTo(1));
            Assert.That(users.GetAtCallCount, Is.EqualTo(1));
            Assert.That(source.GetSidCallCount, Is.EqualTo(1));
            Assert.That(source.GetStringValueCallCount, Is.EqualTo(6));
            Assert.That(snapshots, Has.Count.EqualTo(1));
            AssertSnapshot(snapshots[0], "before");
        }

        [Test]
        public void ManagedSnapshotDoesNotChangeWhenSourceChanges()
        {
            TestCredentialProviderUser source = CreateUser("before");
            var reader = new CredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);
            Assert.That(reader.Read(new TestCredentialProviderUserArray(source), out IReadOnlyList<CredentialProviderUser> snapshots), Is.EqualTo(CredentialProviderAbi.S_OK));

            SetUserValues(source, "after");

            AssertSnapshot(snapshots[0], "before");
            Assert.That(source.GetSidCallCount, Is.EqualTo(1));
            Assert.That(source.GetStringValueCallCount, Is.EqualTo(6));
        }

        [Test]
        public void ManagedSnapshotKeepsMissingPropertyNull()
        {
            TestCredentialProviderUser source = CreateUser("before");
            source.DisplayName = null;
            var reader = new CredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);
            Assert.That(reader.Read(new TestCredentialProviderUserArray(source), out IReadOnlyList<CredentialProviderUser> snapshots), Is.EqualTo(CredentialProviderAbi.S_OK));

            source.DisplayName = "after-display";

            Assert.That(snapshots[0].DisplayName, Is.Null);
            Assert.That(source.GetStringValueCallCount, Is.EqualTo(6));
        }

        [Test]
        public void ManagedSnapshotKeepsFailedPropertyNull()
        {
            TestCredentialProviderUser source = CreateUser("before");
            source.FailedPropertyFormatId = PropertyKeys.PKEY_Identity_DisplayName.FormatID;
            var reader = new CredentialProviderUserSnapshotReader(TraceLoggerFactory.Instance);

            int hresult = reader.Read(new TestCredentialProviderUserArray(source), out IReadOnlyList<CredentialProviderUser> snapshots);

            Assert.That(hresult, Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(snapshots[0].DisplayName, Is.Null);
            Assert.That(source.GetStringValueCallCount, Is.EqualTo(6));
        }

        [Test]
        public void ManagedSetUserArrayReplacesSnapshotBeforeEnumeration()
        {
            var provider = new AbiTestCredentialProvider();
            var firstUsers = new TestCredentialProviderUserArray(CreateUser("first"));
            var secondUsers = new TestCredentialProviderUserArray(CreateUser("second"));

            Assert.That(((ICredentialProviderSetUserArray)provider).SetUserArray(firstUsers), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(((ICredentialProviderSetUserArray)provider).SetUserArray(secondUsers), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(((ICredentialProvider)provider).GetCredentialCount(out uint count, out uint defaultCredential, out int autoLogonWithDefault), Is.EqualTo(CredentialProviderAbi.S_OK));

            Assert.That(count, Is.EqualTo(1));
            Assert.That(provider.SuppliedUsers, Has.Count.EqualTo(1));
            AssertSnapshot(provider.SuppliedUsers[0], "second");
        }

        [Test]
        public void ManagedSetUserArrayKeepsPriorSnapshotWhenLaterReadFails()
        {
            var provider = new AbiTestCredentialProvider();
            var firstUsers = new TestCredentialProviderUserArray(CreateUser("first"));
            var failedUsers = new TestCredentialProviderUserArray(CreateUser("failed"))
            {
                GetCountResult = CredentialProviderAbi.E_FAIL
            };

            Assert.That(((ICredentialProviderSetUserArray)provider).SetUserArray(firstUsers), Is.EqualTo(CredentialProviderAbi.S_OK));
            Assert.That(((ICredentialProviderSetUserArray)provider).SetUserArray(failedUsers), Is.EqualTo(HRESULT.S_FALSE));
            Assert.That(((ICredentialProvider)provider).GetCredentialCount(out uint count, out uint defaultCredential, out int autoLogonWithDefault), Is.EqualTo(CredentialProviderAbi.S_OK));

            Assert.That(provider.SuppliedUsers, Has.Count.EqualTo(1));
            AssertSnapshot(provider.SuppliedUsers[0], "first");
        }

        private static TestCredentialProviderUser CreateUser(string prefix)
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

        private static void SetUserValues(TestCredentialProviderUser user, string prefix)
        {
            user.DirectSid = $"{prefix}-direct-sid";
            user.QualifiedUserName = $"{prefix}-qualified-name";
            user.Sid = $"{prefix}-primary-sid";
            user.UserName = $"{prefix}-user-name";
            user.DisplayName = $"{prefix}-display-name";
            user.LogonStatus = $"{prefix}-logon-status";
            user.ProviderId = $"{prefix}-provider-id";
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
