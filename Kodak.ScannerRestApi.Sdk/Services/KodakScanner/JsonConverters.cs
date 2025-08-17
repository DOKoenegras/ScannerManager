using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner;

public class FallbackEnumConverter<T> : JsonConverter<T> where T : struct, Enum
{
    public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
        {
            if (ParseEnum(typeof(T), reader.GetString(), out var result))
            {
                return (T)result!;
            }
        }

        if (reader.TokenType == JsonTokenType.Number && Enum.IsDefined(typeof(T), reader.GetInt32()))
        {
            return (T)Enum.ToObject(typeof(T), reader.GetInt32());
        }

        return default;
    }

    public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }

    private bool ParseEnum(Type enumType, string? str, out object? value) => Enum.TryParse(enumType, str?.Replace(" ", ""), true, out value);
}

public class FallbackEnumListConverter<T> : JsonConverter<List<T>> where T : struct, Enum
{
    private readonly FallbackEnumConverter<T> _enumConverter = new();

    public override List<T> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var result = new List<T>();

        if (reader.TokenType == JsonTokenType.StartArray)
        {
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndArray)
                {
                    break;
                }

                if (reader.TokenType == JsonTokenType.String || reader.TokenType == JsonTokenType.Number)
                {
                    var enumValue = _enumConverter.Read(ref reader, typeof(T), options);
                    result.Add(enumValue);
                }
                else
                {
                    throw new JsonException($"Invalid enum value in list: {reader.GetString()}");
                }
            }
        }
        else
        {
            throw new JsonException("Expected an array.");
        }

        return result;
    }

    public override void Write(Utf8JsonWriter writer, List<T> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var item in value)
        {
            _enumConverter.Write(writer, item, options);
        }

        writer.WriteEndArray();
    }
}

public class ZeroOneBooleanConverter : JsonConverter<bool>
{
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetInt32() == 1;
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var stringValue = reader.GetString();
            return stringValue == "1" || stringValue?.Equals("true", StringComparison.OrdinalIgnoreCase) == true;
        }

        if (reader.TokenType == JsonTokenType.True)
        {
            return true;
        }

        if (reader.TokenType == JsonTokenType.False)
        {
            return false;
        }

        throw new JsonException("Invalid boolean value.");
    }

    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
    {
        writer.WriteNumberValue(value ? 1 : 0);
    }
}

public class ZeroOneBooleanListConverter : JsonConverter<List<bool>>
{
    private readonly ZeroOneBooleanConverter _converter = new();

    public override List<bool> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var result = new List<bool>();

        if (reader.TokenType == JsonTokenType.StartArray)
        {
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndArray)
                {
                    break;
                }

                if (reader.TokenType == JsonTokenType.Number)
                {
                    result.Add(_converter.Read(ref reader, typeof(bool), options));
                }
                else
                {
                    throw new JsonException($"Invalid enum value in list: {reader.GetString()}");
                }
            }
        }
        else
        {
            throw new JsonException("Expected an array.");
        }

        return result;
    }

    public override void Write(Utf8JsonWriter writer, List<bool> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var item in value)
        {
            _converter.Write(writer, item, options);
        }

        writer.WriteEndArray();
    }
}