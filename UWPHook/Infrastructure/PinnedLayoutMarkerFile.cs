using System.IO;
using UWPHook.Core.Launch;

namespace UWPHook.Infrastructure
{
    /// <summary>
    /// The pinned-layout record as an empty file next to settings.json. Only its presence is read, so a run that is
    /// killed between the pin and the reset leaves the next UWPHook something to go on.
    /// </summary>
    internal sealed class PinnedLayoutMarkerFile(string path) : IPinnedLayoutMarker
    {
        public bool Exists() => File.Exists(path);

        public void Write()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllBytes(path, []);
        }

        public void Delete() => File.Delete(path);
    }
}
