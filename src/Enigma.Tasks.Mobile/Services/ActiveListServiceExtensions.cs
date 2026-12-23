using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Mobile.Resources;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// What every place that meets a refused save does about it.
/// </summary>
internal static class ActiveListServiceExtensions
{
    extension(IActiveListService lists)
    {
        /// <summary>
        /// Reads the lists again after a save was refused because one of them changed elsewhere.
        /// </summary>
        /// <param name="refusal">What the store said.</param>
        /// <param name="cancellationToken">Cancels the read.</param>
        /// <returns>The sentence to report.</returns>
        /// <remarks>
        /// Whatever still waits is written first: a list read before its own save would look, at its
        /// next change, as if somebody else had written it.
        /// </remarks>
        public async Task<string> ReloadAfterAsync(
            ListChangedElsewhereException refusal,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(refusal);

            try
            {
                await lists.FlushAsync(cancellationToken);
                await lists.ReloadAsync(cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The change that was not saved is what matters, and it is reported all the same.
                return refusal.Message;
            }

            return string.Format(CultureInfo.CurrentCulture, Strings.ChangedElsewhere, refusal.Message);
        }
    }
}
