namespace UWPHook.Core.Install;

/// <summary>Where UWPHook runs from, as the folder layout around its exe tells it.</summary>
public enum InstallKind
{
    /// <summary>A folder the exe was copied or extracted into by hand; it is not updated by Velopack.</summary>
    LooseFolder,

    /// <summary>A Velopack install: the exe runs from <c>&lt;root&gt;\current\</c>. See <see cref="InstallLayout"/>.</summary>
    Velopack,

    /// <summary>The exe's own path could not be read.</summary>
    Unknown,
}
