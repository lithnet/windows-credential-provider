using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using Lithnet.CredentialProvider.Interop;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [TestFixture]
    [NonParallelizable]
    public class SerializerPasswordBufferTests
    {
        [Test]
        public void TemporaryPasswordCopyWithEmbeddedNullIsFullyZeroed()
        {
            string value = "Pa55\0word!-serializer-temporary-copy-41c";
            var serializer = new CredentialSerializer(TraceLoggerFactory.Instance);

            using (SecureString password = CreateSecureString(value))
            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                recorder.WatchAllocationsOfSize((value.Length + 1) * sizeof(char));

                CredentialSerialization serialization = serializer.GenerateCredentialSerialization("CONTOSO", "jsmith", password, false, Guid.NewGuid());
                Marshal.FreeCoTaskMem(serialization.SerializationData);

                IList<byte[]> freed = recorder.GetFreedAllocationsOfWatchedSize();

                Assert.That(freed.Count, Is.GreaterThan(0), "The temporary password copy was not freed.");
                Assert.That(freed.All(contents => contents.All(b => b == 0)), Is.True, "The temporary password copy was not zeroed before it was freed.");
            }
        }

        private static SecureString CreateSecureString(string value)
        {
            SecureString secure = new SecureString();

            foreach (char c in value)
            {
                secure.AppendChar(c);
            }

            secure.MakeReadOnly();
            return secure;
        }
    }
}
