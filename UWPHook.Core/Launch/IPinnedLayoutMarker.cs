namespace UWPHook.Core.Launch;

/// <summary>
/// The record that UWPHook pinned Steam Input to a layout and has not reset it yet. A forced layout outlives the
/// UWPHook that asked for it, so this is what tells the next start that there is a pin of UWPHook's own to undo;
/// only whether it is there matters, not what it holds.
/// </summary>
public interface IPinnedLayoutMarker
{
    bool Exists();

    void Write();

    /// <summary>Removes the record; a record that is not there is not an error.</summary>
    void Delete();
}
