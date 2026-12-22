namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// The few things the application asks the operating system to do.
/// </summary>
public interface ISystemInterop
{
    /// <summary>
    /// Opens a folder in the system's file manager.
    /// </summary>
    /// <param name="path">The folder to show.</param>
    /// <returns><see langword="true"/> when the file manager was launched.</returns>
    bool OpenFolder(string path);
}
