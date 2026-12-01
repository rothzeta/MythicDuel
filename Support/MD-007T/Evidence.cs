using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Raqia.Runtime.Contracts.Operations;

namespace MythicDuel.Support.MD007T;

internal static class Evidence
{
    private static readonly JsonSerializerOptions Json = new()
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static void WriteJson(string path, object value) =>
        File.WriteAllText(path, JsonSerializer.Serialize(value, new JsonSerializerOptions(Json) { WriteIndented = true }) + "\n");

    public static void WriteLine(TextWriter writer, object value) => writer.WriteLine(JsonSerializer.Serialize(value, Json));

    public static object FactEntry(Fact fact) => new
    {
        Schema = fact.Kind.Value,
        Payload = Encoding.UTF8.GetString(fact.Payload.Span),
    };

    public static string HashFile(string path) => Hash(File.ReadAllBytes(path));

    public static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    public static void Require(bool condition, string diagnostic)
    {
        if (!condition)
            throw new InvalidOperationException(diagnostic);
    }
}
