using System.Text.Json;
using System.Text.Json.Serialization;

namespace POSSystem.API.Services;

/// <summary>
/// Stored moments are UTC but the database does not say so. Marking them lets the browser show local time.
/// Values at midnight are dates a user picked and are left unmarked.
/// </summary>
public sealed class UtcDateTimeJsonConverter : JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDateTime();

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        if (value.Kind == DateTimeKind.Unspecified && value.TimeOfDay != TimeSpan.Zero)
            value = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        writer.WriteStringValue(value);
    }
}
