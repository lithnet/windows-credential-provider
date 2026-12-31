using System;
using System.Collections.Generic;
using System.Linq;
using System.Security;
using System.Threading;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests.ComInterop
{
    [TestFixture]
    [NonParallelizable]
    [Apartment(ApartmentState.STA)]
    public class ControlFieldStringReleaseTests
    {
        [Test]
        public void SecurePasswordBufferIsZeroedAndFreedAfterSetFieldString()
        {
            var control = new SecurePasswordTextboxControl("password", "Password");

            using (SecureString password = CreateSecureString("Pa55word!"))
            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                control.AssignEvents(events);

                control.Password = password;

                Assert.That(events.SetFieldStringCallCount, Is.EqualTo(1));
                Assert.That(events.LastValue, Is.EqualTo("Pa55word!"));
                AssertFreedAndZeroed(recorder, events.LastPointer);
            }
        }

        [Test]
        public void InsecurePasswordBufferIsZeroedAndFreedAfterSetFieldString()
        {
            var control = new InsecurePasswordTextboxControl("password", "Password");

            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                control.AssignEvents(events);

                control.Password = "Pa55word!";

                Assert.That(events.SetFieldStringCallCount, Is.EqualTo(1));
                Assert.That(events.LastValue, Is.EqualTo("Pa55word!"));
                AssertFreedAndZeroed(recorder, events.LastPointer);
            }
        }

        [Test]
        public void SecurePasswordBufferWithEmbeddedNullIsFullyZeroed()
        {
            var control = new SecurePasswordTextboxControl("password", "Password");

            using (SecureString password = CreateSecureString("Pa55\0word!"))
            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                events.WatchByteLength = ("Pa55\0word!".Length + 1) * 2;
                control.AssignEvents(events);

                control.Password = password;

                Assert.That(events.SetFieldStringCallCount, Is.EqualTo(1));
                AssertFreedAndZeroed(recorder, events.LastPointer);
            }
        }

        [Test]
        public void InsecurePasswordBufferWithEmbeddedNullIsFullyZeroed()
        {
            var control = new InsecurePasswordTextboxControl("password", "Password");

            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                events.WatchByteLength = ("Pa55\0word!".Length + 1) * 2;
                control.AssignEvents(events);

                control.Password = "Pa55\0word!";

                Assert.That(events.SetFieldStringCallCount, Is.EqualTo(1));
                AssertFreedAndZeroed(recorder, events.LastPointer);
            }
        }

        [Test]
        public void SecurePasswordZeroingStaysWithinCopyWhenPasswordIsReplacedDuringUpdate()
        {
            var control = new SecurePasswordTextboxControl("password", "Password");

            using (SecureString password = CreateSecureString("Short-pw-11"))
            using (SecureString replacement = CreateSecureString("A-replacement-password-of-forty-chars-40"))
            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                control.AssignEvents(events);
                recorder.PadNextAllocationOfSize((password.Length + 1) * 2, 128, () => control.SetPasswordInternal(replacement));

                control.Password = password;

                AssertPadIntact(recorder);
            }
        }

        [Test]
        public void InsecurePasswordZeroingStaysWithinCopyWhenPasswordIsReplacedDuringUpdate()
        {
            var control = new InsecurePasswordTextboxControl("password", "Password");
            string password = "Short-pw-11";
            string replacement = "A-replacement-password-of-forty-chars-40";

            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                control.AssignEvents(events);
                recorder.PadNextAllocationOfSize((password.Length + 1) * 2, 128, () => control.SetPasswordInternal(replacement));

                control.Password = password;

                AssertPadIntact(recorder);
            }
        }

        [Test]
        public void TextboxBufferIsFreedAfterSetFieldString()
        {
            var control = new TextboxControl("username", "User name");

            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                control.AssignEvents(events);

                control.Text = "jsmith";

                Assert.That(events.SetFieldStringCallCount, Is.EqualTo(1));
                Assert.That(events.LastValue, Is.EqualTo("jsmith"));
                Assert.That(recorder.TryGetContentsAtFree(events.LastPointer, out _), Is.True, "The string buffer was not freed after SetFieldString returned.");
            }
        }

        [Test]
        public void LabelBufferIsFreedAfterSetFieldString()
        {
            var control = new SmallLabelControl("label", "Initial");

            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                control.AssignEvents(events);

                control.Label = "Updated";

                Assert.That(events.SetFieldStringCallCount, Is.EqualTo(1));
                Assert.That(events.LastValue, Is.EqualTo("Updated"));
                Assert.That(recorder.TryGetContentsAtFree(events.LastPointer, out _), Is.True, "The label buffer was not freed after SetFieldString returned.");
            }
        }

        [Test]
        public void EmptyPasswordPassesNullPointer()
        {
            var control = new InsecurePasswordTextboxControl("password", "Password");

            using (CoTaskMemFreeRecorder recorder = new CoTaskMemFreeRecorder())
            {
                FieldStringRecordingEvents events = new FieldStringRecordingEvents(recorder);
                control.AssignEvents(events);
                control.Password = "x";

                control.Password = string.Empty;

                Assert.That(events.SetFieldStringCallCount, Is.EqualTo(2));
                Assert.That(events.LastPointer, Is.EqualTo(IntPtr.Zero));
            }
        }

        private static void AssertFreedAndZeroed(CoTaskMemFreeRecorder recorder, IntPtr block)
        {
            Assert.That(block, Is.Not.EqualTo(IntPtr.Zero));
            Assert.That(recorder.TryGetContentsAtFree(block, out byte[] contents), Is.True, "The password buffer was not freed after SetFieldString returned.");
            Assert.That(contents.All(b => b == 0), Is.True, "The password buffer was not zeroed before it was freed.");
        }

        private static void AssertPadIntact(CoTaskMemFreeRecorder recorder)
        {
            IList<bool> results = recorder.GetPadIntactResults();
            Assert.That(results.Count, Is.EqualTo(1), "The padded password buffer was not freed.");
            Assert.That(results[0], Is.True, "Memory past the end of the password buffer was overwritten.");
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
