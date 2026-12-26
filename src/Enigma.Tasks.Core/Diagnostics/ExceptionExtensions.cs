using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;

namespace Enigma.Tasks.Core.Diagnostics;

/// <summary>
/// Tells what may go wrong from what must not, and says it to the user.
/// </summary>
public static class ExceptionExtensions
{
    /// <summary>
    /// What a full disk is called: twice on Windows, and ENOSPC everywhere else.
    /// </summary>
    private static readonly int[] DiskFull = [unchecked((int)0x80070070), unchecked((int)0x80070027), 28];

    extension(Exception exception)
    {
        /// <summary>
        /// Whether a file, the database or a server is allowed to fail like this. It is then caught where the
        /// user can be told what failed. Anything else is a mistake in the application: it is not caught, so that
        /// it reaches the last resort with its stack instead of being shown as if a disk were full.
        /// </summary>
        public bool IsExpected
            => exception is ListValidationException or IOException or UnauthorizedAccessException;

        /// <summary>
        /// Gets what happened, in a sentence for the user. What the application throws itself is written for them,
        /// in their language. What the system says is not, and may hold a path: a sentence by kind takes its place,
        /// and the log has the rest.
        /// </summary>
        public string Explanation => exception switch
        {
            ListValidationException or ListStorageException or SecretStoreException or SettingsNotSavedException
                => exception.Message,
            UnauthorizedAccessException => CoreText.NoAccess,
            FileNotFoundException or DirectoryNotFoundException => CoreText.NotFound,
            IOException when DiskFull.Contains(exception.HResult) => CoreText.DiskFull,
            IOException => CoreText.NotReadOrWritten,

            // One with a path is about a value; one about the text itself says where it is.
            JsonException { Path: null, LineNumber: { } line } => CoreText.MistakeOnLine((int)line + 1),
            JsonException => CoreText.ValueNotUnderstood,
            _ => CoreText.UnexpectedFailure,
        };
    }
}
