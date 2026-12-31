using System;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using Lithnet.CredentialProvider.Interop;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests
{
    [TestFixture]
    public class CredentialSerializerTests
    {
        private const string Domain = "CONTOSO";
        private const string Username = "jsmith";
        private const string Password = "P@ssw0rd!";

        [Test]
        public void KerberosInteractiveUnlockLogonMatchesNativeLayout()
        {
#if TEST_X86
            const int expectedSize = 36;
            const int expectedLogonIdOffset = 28;
#elif TEST_X64 || TEST_ARM64
            const int expectedSize = 64;
            const int expectedLogonIdOffset = 56;
#else
#error A test process architecture must be defined by the project.
#endif

            Assert.That(Marshal.SizeOf(typeof(KerberosInteractiveUnlockLogon)), Is.EqualTo(expectedSize));
            Assert.That(Marshal.OffsetOf(typeof(KerberosInteractiveUnlockLogon), nameof(KerberosInteractiveUnlockLogon.LogonId)).ToInt32(), Is.EqualTo(expectedLogonIdOffset));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StringPasswordSerializationIsFullyInitialized(bool isWorkstationUnlock)
        {
            int size = GetExpectedSize();
            DirtyFreedHeapBlocks(size);

            var serializer = new CredentialSerializer(TraceLoggerFactory.Instance);
            CredentialSerialization serialization = serializer.GenerateCredentialSerialization(Domain, Username, Password, isWorkstationUnlock, Guid.NewGuid());

            AssertSerializationMatchesExpected(serialization, isWorkstationUnlock);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void SecureStringPasswordSerializationIsFullyInitialized(bool isWorkstationUnlock)
        {
            int size = GetExpectedSize();
            DirtyFreedHeapBlocks(size);

            using (SecureString securePassword = CreateSecureString(Password))
            {
                var serializer = new CredentialSerializer(TraceLoggerFactory.Instance);
                CredentialSerialization serialization = serializer.GenerateCredentialSerialization(Domain, Username, securePassword, isWorkstationUnlock, Guid.NewGuid());

                AssertSerializationMatchesExpected(serialization, isWorkstationUnlock);
            }
        }

        [TestCase(null, Username, Password, "domain")]
        [TestCase(Domain, null, Password, "username")]
        [TestCase(Domain, Username, null, "password")]
        public void StringPasswordSerializationRejectsNullArguments(string domain, string username, string password, string expectedParameter)
        {
            var serializer = new CredentialSerializer(TraceLoggerFactory.Instance);

            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => serializer.GenerateCredentialSerialization(domain, username, password, false, Guid.NewGuid()));
            Assert.That(ex.ParamName, Is.EqualTo(expectedParameter));
        }

        [TestCase(null, Username, "domain")]
        [TestCase(Domain, null, "username")]
        public void SecureStringPasswordSerializationRejectsNullArguments(string domain, string username, string expectedParameter)
        {
            using (SecureString securePassword = CreateSecureString(Password))
            {
                var serializer = new CredentialSerializer(TraceLoggerFactory.Instance);

                ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => serializer.GenerateCredentialSerialization(domain, username, securePassword, false, Guid.NewGuid()));
                Assert.That(ex.ParamName, Is.EqualTo(expectedParameter));
            }
        }

        [Test]
        public void SecureStringPasswordSerializationRejectsNullPassword()
        {
            var serializer = new CredentialSerializer(TraceLoggerFactory.Instance);

            ArgumentNullException ex = Assert.Throws<ArgumentNullException>(() => serializer.GenerateCredentialSerialization(Domain, Username, (SecureString)null, false, Guid.NewGuid()));
            Assert.That(ex.ParamName, Is.EqualTo("password"));
        }

        private static void AssertSerializationMatchesExpected(CredentialSerialization serialization, bool isWorkstationUnlock)
        {
            try
            {
                byte[] expected = BuildExpectedSerialization(isWorkstationUnlock);
                Assert.That(serialization.SerializationSize, Is.EqualTo((uint)expected.Length));

                byte[] actual = new byte[expected.Length];
                Marshal.Copy(serialization.SerializationData, actual, 0, actual.Length);

                int logonIdOffset = Marshal.OffsetOf(typeof(KerberosInteractiveUnlockLogon), nameof(KerberosInteractiveUnlockLogon.LogonId)).ToInt32();
                Assert.That(BitConverter.ToInt64(actual, logonIdOffset), Is.EqualTo(0L), "LogonId must be zero");

                Assert.That(actual, Is.EqualTo(expected));
            }
            finally
            {
                PInvoke.SecureZeroMemory(serialization.SerializationData, serialization.SerializationSize);
                Marshal.FreeCoTaskMem(serialization.SerializationData);
            }
        }

        private static byte[] BuildExpectedSerialization(bool isWorkstationUnlock)
        {
            int headerSize = Marshal.SizeOf(typeof(KerberosInteractiveUnlockLogon));
            byte[] expected = new byte[GetExpectedSize()];

            uint submitType = (uint)(isWorkstationUnlock ? KerbLogonSubmitType.WorkstationUnlockLogon : KerbLogonSubmitType.InteractiveLogon);
            WriteBytes(expected, Marshal.OffsetOf(typeof(KerberosInteractiveUnlockLogon), nameof(KerberosInteractiveUnlockLogon.SubmitType)).ToInt32(), BitConverter.GetBytes(submitType));

            int domainOffset = headerSize;
            int usernameOffset = domainOffset + Encoding.Unicode.GetMaxByteCount(Domain.Length);
            int passwordOffset = usernameOffset + Encoding.Unicode.GetMaxByteCount(Username.Length);

            WriteString(expected, nameof(KerberosInteractiveUnlockLogon.LogonDomainName), Domain, domainOffset);
            WriteString(expected, nameof(KerberosInteractiveUnlockLogon.Username), Username, usernameOffset);
            WriteString(expected, nameof(KerberosInteractiveUnlockLogon.Password), Password, passwordOffset);

            return expected;
        }

        private static void WriteString(byte[] target, string fieldName, string value, int bufferOffset)
        {
            int fieldOffset = Marshal.OffsetOf(typeof(KerberosInteractiveUnlockLogon), fieldName).ToInt32();
            int lengthOffset = fieldOffset + Marshal.OffsetOf(typeof(LsaStringUni), nameof(LsaStringUni.Length)).ToInt32();
            int maxLengthOffset = fieldOffset + Marshal.OffsetOf(typeof(LsaStringUni), nameof(LsaStringUni.MaxLength)).ToInt32();
            int bufferFieldOffset = fieldOffset + Marshal.OffsetOf(typeof(LsaStringUni), nameof(LsaStringUni.Buffer)).ToInt32();

            WriteBytes(target, lengthOffset, BitConverter.GetBytes((ushort)(value.Length * sizeof(char))));
            WriteBytes(target, maxLengthOffset, BitConverter.GetBytes((ushort)Encoding.Unicode.GetMaxByteCount(value.Length)));

            if (IntPtr.Size == 8)
            {
                WriteBytes(target, bufferFieldOffset, BitConverter.GetBytes((long)bufferOffset));
            }
            else
            {
                WriteBytes(target, bufferFieldOffset, BitConverter.GetBytes(bufferOffset));
            }

            WriteBytes(target, bufferOffset, Encoding.Unicode.GetBytes(value));
        }

        private static void WriteBytes(byte[] target, int offset, byte[] value)
        {
            Buffer.BlockCopy(value, 0, target, offset, value.Length);
        }

        private static int GetExpectedSize()
        {
            return Marshal.SizeOf(typeof(KerberosInteractiveUnlockLogon)) +
                Encoding.Unicode.GetMaxByteCount(Domain.Length) +
                Encoding.Unicode.GetMaxByteCount(Username.Length) +
                Encoding.Unicode.GetMaxByteCount(Password.Length);
        }

        private static void DirtyFreedHeapBlocks(int size)
        {
            const int blockCount = 32;
            IntPtr[] blocks = new IntPtr[blockCount];

            for (int i = 0; i < blockCount; i++)
            {
                blocks[i] = Marshal.AllocCoTaskMem(size);

                for (int j = 0; j < size; j++)
                {
                    Marshal.WriteByte(blocks[i], j, 0xCC);
                }
            }

            for (int i = 0; i < blockCount; i++)
            {
                Marshal.FreeCoTaskMem(blocks[i]);
            }
        }

        private static SecureString CreateSecureString(string value)
        {
            SecureString secureString = new SecureString();

            foreach (char c in value)
            {
                secureString.AppendChar(c);
            }

            secureString.MakeReadOnly();
            return secureString;
        }
    }
}
