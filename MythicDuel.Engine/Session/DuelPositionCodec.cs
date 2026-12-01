using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using MythicDuel.Engine.FixtureCombat.Resolution;
using Raqia.Runtime.Contracts;

namespace MythicDuel.Engine.Session;

public static class DuelPositionCodec
{
    public static readonly SchemaId Schema = new("mythicduel.duel-position-v1");

    public static CanonicalPayload Encode(DuelPosition position) => FixtureEncoding.Encode(position);

    public static DuelPosition Decode(CanonicalPayload payload) => FixtureEncoding.Decode<DuelPosition>(payload);
}

internal static class FixtureEncoding
{
    internal static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        IgnoreReadOnlyProperties = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { FixtureCombatFacts.ConfigureJsonType } },
    };

    internal static CanonicalPayload Encode<T>(T value) =>
        CanonicalPayload.CopyOf(JsonSerializer.SerializeToUtf8Bytes(value, Options));

    internal static T Decode<T>(CanonicalPayload payload) where T : class
    {
        var value = JsonSerializer.Deserialize<T>(payload.Span, Options);
        if (value is null || !payload.Equals(Encode(value)))
            throw new JsonException("Expected a canonical fixture payload.");
        return value;
    }
}
