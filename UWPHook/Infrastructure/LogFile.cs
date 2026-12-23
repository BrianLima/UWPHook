using System.IO;
using System.Text;

namespace UWPHook.Infrastructure
{
    /// <summary>Reads the end of application.log without pulling a rotated 10 MB file into memory.</summary>
    internal static class LogFile
    {
        /// <summary>UTF-8 spends at most this many bytes on one character, so this many times the cap holds it all.</summary>
        private const int MaxBytesPerCharacter = 4;

        /// <summary>
        /// The last <paramref name="characters"/> characters of <paramref name="path"/>, give or take the line the
        /// read started in the middle of, which the report drops. Empty when the file cannot be read; Serilog keeps
        /// it open while UWPHook runs, so it is opened for shared reading.
        /// </summary>
        public static string Tail(string path, int characters)
        {
            try
            {
                using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var bytes = (long)characters * MaxBytesPerCharacter;
                if (file.Length > bytes) file.Seek(-bytes, SeekOrigin.End);

                using var reader = new StreamReader(file, Encoding.UTF8, detectEncodingFromByteOrderMarks: false);
                return reader.ReadToEnd();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                return "";
            }
        }
    }
}
