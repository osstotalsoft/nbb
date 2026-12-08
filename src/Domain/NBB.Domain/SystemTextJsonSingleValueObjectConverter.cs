// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using System;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NBB.Domain
{
    /// <summary>
    /// The System.Text.Json counterpart of <see cref="SingleValueObjectConverter"/>: writes a
    /// <see cref="SingleValueObject{TValue}"/> (such as an <see cref="Identity{TValue}"/>) as its bare value,
    /// and reads it back through the constructor that takes that value.
    /// Its JSON is the same, so it reads what <see cref="SingleValueObjectConverter"/> wrote.
    /// </summary>
    public sealed class SystemTextJsonSingleValueObjectConverter : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert) => GetValueType(typeToConvert) != null;

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            var converterType = typeof(ValueConverter<,>).MakeGenericType(typeToConvert, GetValueType(typeToConvert));

            return (JsonConverter)Activator.CreateInstance(converterType);
        }

        private static Type GetValueType(Type type)
        {
            for (var currentType = type; currentType != null; currentType = currentType.BaseType)
            {
                if (currentType.IsGenericType && currentType.GetGenericTypeDefinition() == typeof(SingleValueObject<>))
                {
                    return currentType.GenericTypeArguments[0];
                }
            }

            return null;
        }

        private sealed class ValueConverter<TObject, TValue> : JsonConverter<TObject>
        {
            private readonly ConstructorInfo _constructor = typeof(TObject).GetConstructor(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, [typeof(TValue)], null);

            // Like SingleValueObjectConverter, JSON null is read through the constructor: StringId(null), not null.
            public override bool HandleNull => true;

            public override TObject Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (_constructor == null || typeof(TObject).IsAbstract)
                {
                    throw new JsonException(
                        $"No suitable constructor found for {typeof(TObject).Name} with parameter of type {typeof(TValue).Name}");
                }

                var value = JsonSerializer.Deserialize<TValue>(ref reader, options);

                return (TObject)_constructor.Invoke([value]);
            }

            public override void Write(Utf8JsonWriter writer, TObject value, JsonSerializerOptions options)
            {
                if (value is SingleValueObject<TValue> singleValueObject)
                {
                    JsonSerializer.Serialize(writer, singleValueObject.Value, options);
                }
                else
                {
                    writer.WriteNullValue();
                }
            }
        }
    }
}
