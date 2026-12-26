using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Storage;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// What every place that meets a refused save does about it.
/// </summary>
public static class ActiveListServiceExtensions
{
    extension(IActiveListService lists)
    {
        /// <summary>
        /// Reads the lists again after a save was refused because one of them changed elsewhere.
        /// </summary>
        /// <param name="refusal">What the store said.</param>
        /// <param name="logger">Keeps why the lists could not be read, which is not what is reported.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The sentence to report.</returns>
        public async Task<string> ReloadAfterAsync(
            ListChangedElsewhereException refusal,
            ILogger logger,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(refusal);
            ArgumentNullException.ThrowIfNull(logger);

            try
            {
                await lists.RefreshAsync(cancellationToken).ConfigureAwait(true);
            }
            catch (Exception exception) when (exception.IsExpected)
            {
                // The change that was not saved is what matters, and it is reported all the same.
                logger.LogFailure(exception, "Reading the lists again");

                return refusal.Message;
            }

            return CoreText.Reloaded(refusal.Message);
        }
    }
}
