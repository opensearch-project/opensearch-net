/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using OpenSearch.Client;
using OpenSearch.Net;
using OpenSearch.OpenSearch.Xunit.XunitPlumbing;

namespace Tests.OpenSearch.Client.Serialization
{
    /// <summary>
    /// Tests source serializer selection and verifies that the converter leaves the reader on the last token of
    /// the consumed value.
    /// </summary>
    public class SourceConverterTests
    {
        public class Doc
        {
            public string Name { get; set; }
        }

        private static SourceConverter<Doc> Converter()
        {
            var settings = new ConnectionSettings(new SingleNodeConnectionPool(new System.Uri("http://localhost:9200")));
            return new SourceConverter<Doc>(settings);
        }

        [U]
        public void Read_BuiltInSerializer_UsesSourceSettingsAndLeavesSiblingReadable()
        {
            var settings = new ConnectionSettings().UseSystemTextJson().DefaultFieldNameInferrer(name => "source_" + name);
            var converter = new SourceConverter<Doc>(settings);
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes("""[{"source_Name":"café"},2]"""));
            reader.Read(); // StartArray
            reader.Read(); // StartObject

            var result = converter.Read(ref reader, typeof(Doc), new JsonSerializerOptions());

            result.Name.Should().Be("café");
            reader.TokenType.Should().Be(JsonTokenType.EndObject);
            reader.Read().Should().BeTrue();
            reader.GetInt32().Should().Be(2);
        }

        [U]
        public void Read_CustomSerializer_ReceivesUnmodifiedJsonAndControlsTheResult()
        {
            var sourceSerializer = new RecordingSourceSerializer();
            var pool = new SingleNodeConnectionPool(new Uri("http://localhost:9200"));
            var settings = new ConnectionSettings(pool, (_, _) => sourceSerializer).UseSystemTextJson();
            var converter = new SourceConverter<Doc>(settings);
            const string source = """{"name" : "caf\u00e9", "ignored": [ 1.00, true ]}""";
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes("[" + source + ",2]"));
            reader.Read(); // StartArray
            reader.Read(); // StartObject

            var result = converter.Read(ref reader, typeof(Doc), new JsonSerializerOptions());

            result.Name.Should().Be("from custom serializer");
            sourceSerializer.Json.Should().Be(source);
            reader.TokenType.Should().Be(JsonTokenType.EndObject);
            reader.Read().Should().BeTrue();
            reader.GetInt32().Should().Be(2);
        }

        private sealed class RecordingSourceSerializer : IOpenSearchSerializer
        {
            public string Json { get; private set; }

            public T Deserialize<T>(Stream stream)
            {
                using var reader = new StreamReader(stream, Encoding.UTF8, false, 1024, leaveOpen: true);
                Json = reader.ReadToEnd();
                return (T)(object)new Doc { Name = "from custom serializer" };
            }

            public object Deserialize(Type type, Stream stream) => throw new NotSupportedException();
            public Task<T> DeserializeAsync<T>(Stream stream, CancellationToken cancellationToken) => throw new NotSupportedException();
            public Task<object> DeserializeAsync(Type type, Stream stream, CancellationToken cancellationToken) => throw new NotSupportedException();
            public void Serialize<T>(T data, Stream stream, SerializationFormatting formatting) => throw new NotSupportedException();
            public Task SerializeAsync<T>(T data, Stream stream, SerializationFormatting formatting, CancellationToken cancellationToken) =>
                throw new NotSupportedException();
        }

        [U]
        public void Read_NullValueFollowedBySibling_LeavesReaderOnNullNotSibling()
        {
            // {"a":null,"b":1} — position the reader on a's null value, call Read, and assert it stays on the Null
            // token. If Read over-reads, the reader lands on the "b" property name and the caller would skip it.
            var bytes = Encoding.UTF8.GetBytes(@"{""a"":null,""b"":1}");
            var reader = new Utf8JsonReader(bytes);
            reader.Read();                       // StartObject
            reader.Read();                       // PropertyName "a"
            reader.Read();                       // Null (a's value) — where the framework hands off to the converter
            reader.TokenType.Should().Be(JsonTokenType.Null);

            var result = Converter().Read(ref reader, typeof(Doc), new JsonSerializerOptions());

            result.Should().BeNull();
            // Contract: still on the Null token, so the outer reader advances to "b" next (not past it).
            reader.TokenType.Should().Be(JsonTokenType.Null,
                "Read must leave the reader on the value's last token, not advance onto the following property");

            reader.Read();
            reader.TokenType.Should().Be(JsonTokenType.PropertyName);
            reader.GetString().Should().Be("b", "the sibling property must still be readable, not skipped");
        }
    }
}
