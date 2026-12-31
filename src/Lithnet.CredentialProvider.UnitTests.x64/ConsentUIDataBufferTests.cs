using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Lithnet.CredentialProvider.Interop;
using Lithnet.CredentialProvider.UnitTests.ComInterop;
using NUnit.Framework;

namespace Lithnet.CredentialProvider.UnitTests
{
    public class ConsentUIDataBufferTests
    {
        private const string ExecutablePath = "C:\\Windows\\System32\\cmd.exe";
        private const string CommandLine = "\"C:\\Windows\\System32\\cmd.exe\" /c exit";

        [SetUp]
        public void Setup()
        {
            ConsentUIData.HeaderSize = ConsentUIData.v1HeaderSize;
        }

        [Test]
        public void GetConsentUIDataParsesWellFormedStructure()
        {
            byte[] data = CreateExeStructure(string.Empty, true);

            var d = (ConsentUIDataExe)ConsentUIData.GetConsentUIData(data);

            Assert.AreEqual(ConsentUIType.Exe, d.Type);
            Assert.AreEqual(ExecutablePath, d.ExecutablePath);
            Assert.AreEqual(ExecutablePath, d.Unknown1);
            Assert.AreEqual(CommandLine, d.CommandLine);
            Assert.AreEqual(string.Empty, d.Unknown2);
            CollectionAssert.AreEqual(data, d.GetRawData());
        }

        [Test]
        public void GetConsentUIDataParsesCorrectlyUnderFinalizerPressure()
        {
            byte[] data = CreateExeStructure(string.Empty, true);

            using (var stop = new ManualResetEventSlim(false))
            {
                var pressure = new Thread(() =>
                {
                    while (!stop.IsSet)
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();

                        IntPtr p = Marshal.AllocHGlobal(data.Length);

                        for (int i = 0; i < data.Length; i++)
                        {
                            Marshal.WriteByte(p, i, 0xFF);
                        }

                        Marshal.FreeHGlobal(p);
                    }
                });

                pressure.IsBackground = true;
                pressure.Start();

                try
                {
                    for (int i = 0; i < 2000; i++)
                    {
                        var d = (ConsentUIDataExe)ConsentUIData.GetConsentUIData(data);
                        Assert.AreEqual(ExecutablePath, d.ExecutablePath);
                        Assert.AreEqual(ExecutablePath, d.Unknown1);
                        Assert.AreEqual(CommandLine, d.CommandLine);
                        Assert.AreEqual(string.Empty, d.Unknown2);
                    }
                }
                finally
                {
                    stop.Set();
                    pressure.Join();
                }
            }
        }

        [TestCase(0)]
        [TestCase(7)]
        public void GetConsentUIDataThrowsOnBufferShorterThanHeader(int length)
        {
            AssertShortBufferThrows(length);
        }

        [Test]
        public void GetConsentUIDataThrowsOnBufferOneByteShorterThanHeader()
        {
            AssertShortBufferThrows(ConsentUIData.HeaderSize - 1);
        }

        [Test]
        public void ConstructorThrowsWhenStructureIsTooSmallForTypeSpecificData()
        {
            int declaredSize = ConsentUIData.HeaderSize + 4;
            byte[] buffer = new byte[ConsentUIData.HeaderSize + Marshal.SizeOf<ConsentUIStructureExe>()];
            WriteHeader(buffer, declaredSize);

            using (SafeHGlobalHandle p = CopyToUnmanaged(buffer))
            {
                Assert.Throws<InvalidDataException>(() => new ConsentUIDataExe(p.ToIntPtr(), declaredSize));
            }
        }

        [Test]
        public void ConstructorThrowsWhenTrailingStringIsNotTerminatedWithinStructure()
        {
            byte[] data = CreateExeStructure("trailing", false);
            byte[] trailer = Encoding.Unicode.GetBytes(new string('A', 32) + "\0");
            byte[] buffer = new byte[data.Length + trailer.Length];
            Buffer.BlockCopy(data, 0, buffer, 0, data.Length);
            Buffer.BlockCopy(trailer, 0, buffer, data.Length, trailer.Length);

            using (SafeHGlobalHandle p = CopyToUnmanaged(buffer))
            {
                Assert.Throws<InvalidDataException>(() => new ConsentUIDataExe(p.ToIntPtr(), data.Length));
            }
        }

        [TestCase(ConsentUIHostileOffset.EqualToSize)]
        [TestCase(ConsentUIHostileOffset.BeyondSize)]
        [TestCase(ConsentUIHostileOffset.InsideHeader)]
        [TestCase(ConsentUIHostileOffset.InsideTypeSpecificStructure)]
        [TestCase(ConsentUIHostileOffset.Negative)]
        [TestCase(ConsentUIHostileOffset.MaximumValue)]
        public void GetConsentUIDataThrowsOnHostileStringOffset(ConsentUIHostileOffset kind)
        {
            byte[] data = CreateExeStructure(string.Empty, true);
            long offset = GetHostileOffset(kind, data.Length);
            WriteIntPtr(data, ConsentUIData.HeaderSize + FieldOffset("oCommandLine"), offset);

            Assert.Throws<InvalidDataException>(() => ConsentUIData.GetConsentUIData(data));
        }

        [Test]
        public void GetConsentUIDataThrowsWhenStringRunsPastEndOfStructure()
        {
            byte[] data = CreateExeStructure("unterminated", false);

            Assert.Throws<InvalidDataException>(() => ConsentUIData.GetConsentUIData(data));
        }

        [Test]
        public void ConstructorDoesNotReadPastShortBuffer()
        {
            byte[] data = new byte[7];
            Buffer.BlockCopy(BitConverter.GetBytes(data.Length), 0, data, 0, 4);

            using (GuardedNativeBuffer buffer = GuardedNativeBuffer.CreateReadOnlyBytes(data))
            {
                Assert.Throws<InvalidDataException>(() => new ConsentUIDataExe(buffer.Value, data.Length));
            }
        }

        [Test]
        public void ConstructorDoesNotReadPastUnterminatedTrailingString()
        {
            byte[] data = CreateExeStructure("unterminated", false);

            using (GuardedNativeBuffer buffer = GuardedNativeBuffer.CreateReadOnlyBytes(data))
            {
                Assert.Throws<InvalidDataException>(() => new ConsentUIDataExe(buffer.Value, data.Length));
            }
        }

        private static long GetHostileOffset(ConsentUIHostileOffset kind, int size)
        {
            switch (kind)
            {
                case ConsentUIHostileOffset.EqualToSize:
                    return size;
                case ConsentUIHostileOffset.BeyondSize:
                    return size + 4096;
                case ConsentUIHostileOffset.InsideHeader:
                    return 4;
                case ConsentUIHostileOffset.InsideTypeSpecificStructure:
                    return ConsentUIData.HeaderSize + FieldOffset("oCommandLine");
                case ConsentUIHostileOffset.Negative:
                    return -2;
                default:
                    return IntPtr.Size == 8 ? long.MaxValue : int.MaxValue;
            }
        }

        private static void AssertShortBufferThrows(int length)
        {
            byte[] data = new byte[length];

            if (length >= 4)
            {
                Buffer.BlockCopy(BitConverter.GetBytes(length), 0, data, 0, 4);
            }

            if (length >= 8)
            {
                Buffer.BlockCopy(BitConverter.GetBytes((int)ConsentUIType.Exe), 0, data, 4, 4);
            }

            Assert.Throws<InvalidDataException>(() => ConsentUIData.GetConsentUIData(data));
        }

        private static byte[] CreateExeStructure(string lastString, bool terminateLastString)
        {
            int bodyOffset = ConsentUIData.HeaderSize;
            int stringsOffset = bodyOffset + Marshal.SizeOf<ConsentUIStructureExe>();

            byte[] executablePath = Encoding.Unicode.GetBytes(ExecutablePath + "\0");
            byte[] commandLine = Encoding.Unicode.GetBytes(CommandLine + "\0");
            byte[] last = Encoding.Unicode.GetBytes(terminateLastString ? lastString + "\0" : lastString);

            int oExecutablePath1 = stringsOffset;
            int oExecutablePath2 = oExecutablePath1 + executablePath.Length;
            int oCommandLine = oExecutablePath2 + executablePath.Length;
            int oUnknown0 = oCommandLine + commandLine.Length;
            int size = oUnknown0 + last.Length;

            byte[] data = new byte[size];
            WriteHeader(data, size);
            WriteIntPtr(data, bodyOffset + FieldOffset("oExecutablePath1"), oExecutablePath1);
            WriteIntPtr(data, bodyOffset + FieldOffset("oExecutablePath2"), oExecutablePath2);
            WriteIntPtr(data, bodyOffset + FieldOffset("oCommandLine"), oCommandLine);
            WriteIntPtr(data, bodyOffset + FieldOffset("oUnknown0"), oUnknown0);

            Buffer.BlockCopy(executablePath, 0, data, oExecutablePath1, executablePath.Length);
            Buffer.BlockCopy(executablePath, 0, data, oExecutablePath2, executablePath.Length);
            Buffer.BlockCopy(commandLine, 0, data, oCommandLine, commandLine.Length);
            Buffer.BlockCopy(last, 0, data, oUnknown0, last.Length);

            return data;
        }

        private static void WriteHeader(byte[] data, int size)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(size), 0, data, 0, 4);
            Buffer.BlockCopy(BitConverter.GetBytes((int)ConsentUIType.Exe), 0, data, 4, 4);
        }

        private static int FieldOffset(string fieldName)
        {
            return Marshal.OffsetOf(typeof(ConsentUIStructureExe), fieldName).ToInt32();
        }

        private static void WriteIntPtr(byte[] data, int offset, long value)
        {
            byte[] bytes = IntPtr.Size == 8 ? BitConverter.GetBytes(value) : BitConverter.GetBytes((int)value);
            Buffer.BlockCopy(bytes, 0, data, offset, bytes.Length);
        }

        private static SafeHGlobalHandle CopyToUnmanaged(byte[] data)
        {
            SafeHGlobalHandle p = SafeHGlobalHandle.AllocHGlobal(data.Length);
            Marshal.Copy(data, 0, p.ToIntPtr(), data.Length);
            return p;
        }
    }
}
