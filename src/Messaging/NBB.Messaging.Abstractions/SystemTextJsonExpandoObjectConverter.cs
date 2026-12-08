// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Dynamic;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NBB.Messaging.Abstractions
{
    /// <summary>
    /// Reads an <see cref="ExpandoObject"/> with the value types Newtonsoft.Json gives it, so code reading an untyped
    /// payload as <c>dynamic</c> works with either serializer: nested objects are <see cref="ExpandoObject"/>s,
    /// arrays are <see cref="List{T}"/>s of objects, integers are <see cref="long"/>s (<see cref="BigInteger"/>s when
    /// too large), other numbers are <see cref="double"/>s and ISO 8601 date-time strings are <see cref="DateTime"/>s.
    /// System.Text.Json alone would give <see cref="JsonElement"/> values.
    /// It writes numbers like Newtonsoft.Json too (<c>1.0</c> for a whole <see cref="double"/>, a
    /// <see cref="BigInteger"/> as a number), so what it reads keeps its types when it is written again.
    /// </summary>
    internal sealed class SystemTextJsonExpandoObjectConverter : JsonConverter<ExpandoObject>
    {
        // The shortest date-time Newtonsoft.Json reads from a string: yyyy-MM-ddTHH:mm:ss
        private const int MinDateTimeLength = 19;

        public override ExpandoObject Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
                throw new JsonException($"Expected a JSON object for {nameof(ExpandoObject)}, found {reader.TokenType}");

            using var document = JsonDocument.ParseValue(ref reader);

            return ToExpandoObject(document.RootElement);
        }

        public override void Write(Utf8JsonWriter writer, ExpandoObject value, JsonSerializerOptions options) =>
            WriteValue(writer, value, options);

        private static void WriteValue(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            switch (value)
            {
                case null:
                    writer.WriteNullValue();
                    break;
                case IDictionary<string, object> properties:
                    writer.WriteStartObject();
                    foreach (var (name, propertyValue) in properties)
                    {
                        writer.WritePropertyName(name);
                        WriteValue(writer, propertyValue, options);
                    }
                    writer.WriteEndObject();
                    break;
                case IList items when value is not byte[]:
                    writer.WriteStartArray();
                    foreach (var item in items)
                        WriteValue(writer, item, options);
                    writer.WriteEndArray();
                    break;
                case double number when double.IsFinite(number):
                    writer.WriteRawValue(WithDecimalPlace(number.ToString("R", CultureInfo.InvariantCulture)));
                    break;
                case BigInteger number:
                    writer.WriteRawValue(number.ToString(CultureInfo.InvariantCulture));
                    break;
                default:
                    JsonSerializer.Serialize(writer, value, value.GetType(), options);
                    break;
            }
        }

        private static string WithDecimalPlace(string number) =>
            number.AsSpan().IndexOfAny('.', 'e', 'E') >= 0 ? number : number + ".0";

        private static ExpandoObject ToExpandoObject(JsonElement element)
        {
            var expando = new ExpandoObject();
            var properties = (IDictionary<string, object>)expando;

            foreach (var property in element.EnumerateObject())
                properties[property.Name] = ToValue(property.Value);

            return expando;
        }

        private static object ToValue(JsonElement element) =>
            element.ValueKind switch
            {
                JsonValueKind.Object => ToExpandoObject(element),
                JsonValueKind.Array => ToList(element),
                JsonValueKind.String => ToStringOrDateTime(element),
                JsonValueKind.Number => ToNumber(element),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => null
            };

        private static List<object> ToList(JsonElement element)
        {
            var list = new List<object>(element.GetArrayLength());

            foreach (var item in element.EnumerateArray())
                list.Add(ToValue(item));

            return list;
        }

        private static object ToStringOrDateTime(JsonElement element)
        {
            var value = element.GetString();

            // Like Newtonsoft.Json: a date and a time, with the offset ones converted to local time
            return value.Length >= MinDateTimeLength && value[10] == 'T' && element.TryGetDateTime(out var dateTime)
                ? dateTime
                : value;
        }

        private static object ToNumber(JsonElement element)
        {
            var text = element.GetRawText();

            if (text.AsSpan().IndexOfAny('.', 'e', 'E') >= 0)
                return element.GetDouble();

            if (element.TryGetInt64(out var integer))
                return integer;

            return BigInteger.Parse(text, CultureInfo.InvariantCulture);
        }
    }
}
