using System.Text.Json.Serialization;

namespace Enigma.Tasks.Core.Storage.Offline;

/// <summary>
/// The source-generated serializer for what <see cref="ServerCopy"/> holds: an Android Release build is trimmed,
/// and has no other.
/// </summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(KeptList))]
[JsonSerializable(typeof(KeptSharing))]
internal sealed partial class ServerCopyJsonContext : JsonSerializerContext
{
}
