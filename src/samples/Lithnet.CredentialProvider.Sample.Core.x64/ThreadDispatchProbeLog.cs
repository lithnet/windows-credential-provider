using System;
using System.IO;
using System.Text;

namespace Lithnet.CredentialProvider.Samples
{
    internal static class ThreadDispatchProbeLog
    {
        private static readonly object SyncRoot = new object();

        internal static string FilePath => Path.Combine(
            Path.GetTempPath(),
            "Lithnet.CredentialProvider.ThreadDispatchProbe.log");

        internal static void Reset()
        {
            lock (SyncRoot)
            {
                File.WriteAllText(FilePath, string.Empty, new UTF8Encoding(false));
            }
        }

        internal static void Write(string message)
        {
            lock (SyncRoot)
            {
                File.AppendAllText(
                    FilePath,
                    $"{DateTimeOffset.Now:O} {message}{Environment.NewLine}",
                    new UTF8Encoding(false));
            }
        }
    }
}
