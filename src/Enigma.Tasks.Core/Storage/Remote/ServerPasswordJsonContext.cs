using System.Text.Json.Serialization;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// The source-generated serializer for the secret kept in the protected storage.
/// </summary>
/// <remarks>
/// Generated because the Android build is trimmed, as for the settings file. A document that misses a
/// member, or holds <c>null</c> for one, is refused rather than read as an empty server.
/// </remarks>
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    RespectNullableAnnotations = true,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(ServerPassword))]
internal sealed partial class ServerPasswordJsonContext : JsonSerializerContext
{
}
