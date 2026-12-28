using System;
using System.Diagnostics;
using System.Threading.Tasks;
using Xunit;

namespace Enigma.Tasks.Tests.Shared;

/// <summary>
/// Waits for what happens on its own time: a test that slept instead would be slow, or wrong now and then.
/// </summary>
internal static class Eventually
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    /// <summary>
    /// Waits until something is so.
    /// </summary>
    /// <param name="happened">Says whether it is.</param>
    /// <param name="what">What is waited for, for the test that waits in vain.</param>
    /// <returns>A task that completes once it is so.</returns>
    public static async Task IsTrueAsync(Func<bool> happened, string what)
    {
        long start = Stopwatch.GetTimestamp();

        while (!happened())
        {
            Assert.True(Stopwatch.GetElapsedTime(start) < Limit, $"Waited in vain: {what}.");
            await Task.Delay(TimeSpan.FromMilliseconds(5), TestContext.Current.CancellationToken);
        }
    }
}
