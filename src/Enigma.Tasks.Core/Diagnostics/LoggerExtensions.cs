using System;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Diagnostics;

/// <summary>
/// What a failure leaves in the log, once the user was told.
/// </summary>
public static class LoggerExtensions
{
    extension(ILogger logger)
    {
        /// <summary>
        /// Logs a failure that is handled where it is logged.
        /// </summary>
        /// <param name="exception">What was caught.</param>
        /// <param name="operation">What was being done, always the same words for the same place in the code.</param>
        /// <remarks>
        /// Two of them are no failure of the application, and are noted without their exception: a file that is
        /// not a list, and a list that somebody else changed first. The message of the latter names the list,
        /// and what the user writes in this application has no place in its log.
        /// </remarks>
        public void LogFailure(Exception exception, string operation)
        {
            ArgumentNullException.ThrowIfNull(logger);
            ArgumentNullException.ThrowIfNull(exception);

            switch (exception)
            {
                case ListValidationException:
                    logger.LogInformation("{Operation}: the file is not one that can be read", operation);
                    break;

                case ListChangedElsewhereException:
                    logger.LogInformation("{Operation}: somebody else changed the list first", operation);
                    break;

                default:
                    logger.LogError(exception, "{Operation} failed", operation);
                    break;
            }
        }
    }
}
