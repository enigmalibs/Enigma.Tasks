using System;
using System.IO;
using Enigma.Tasks.Core.Serialization;

namespace Enigma.Tasks.Core.Diagnostics;

/// <summary>
/// Tells what may go wrong from what must not.
/// </summary>
public static class ExceptionExtensions
{
    extension(Exception exception)
    {
        /// <summary>
        /// Whether a file, the database or a server is allowed to fail like this. It is then caught where the
        /// user can be told what failed. Anything else is a mistake in the application: it is not caught, so that
        /// it reaches the last resort with its stack instead of being shown as if a disk were full.
        /// </summary>
        public bool IsExpected
            => exception is ListValidationException or IOException or UnauthorizedAccessException;
    }
}
