using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// Reads a file somebody picked, without trusting its size.
/// </summary>
internal static class BoundedText
{
    /// <summary>
    /// Reads a stream as text, giving up once it passes a bound.
    /// </summary>
    /// <param name="source">The stream to read.</param>
    /// <param name="maxBytes">The most it may hold.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>
    /// The text, a UTF-8 byte-order mark dropped if there was one, or <see langword="null"/> when the stream
    /// holds more.
    /// </returns>
    public static async Task<string?> ReadAsync(Stream source, int maxBytes, CancellationToken cancellationToken)
    {
        using MemoryStream buffer = new();
        byte[] chunk = new byte[81920];
        int read;

        while ((read = await source.ReadAsync(chunk, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (buffer.Length + read > maxBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        buffer.Position = 0;

        using StreamReader reader = new(buffer, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    }
}
