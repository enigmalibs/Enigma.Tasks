using System;
using System.IO;

namespace Enigma.Tasks.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Finds the repository the tests were built from, for those that read its packaging files.
/// </summary>
public static class RepositoryRoot
{
    /// <summary>
    /// The first directory above the test's output that holds the solution.
    /// </summary>
    public static string Path { get; } = Find();

    private static string Find()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(System.IO.Path.Combine(directory.FullName, "Enigma.Tasks.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The repository root was not found above " + AppContext.BaseDirectory);
    }
}
