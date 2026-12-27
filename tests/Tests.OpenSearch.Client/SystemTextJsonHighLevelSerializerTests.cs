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
    /// Tests for <see cref="SystemTextJsonHighLevelSerializer"/> — verifies the System.Text.Json based high-level
    /// serializer is driven by the runtime <see cref="IConnectionSettingsValues"/> configuration (field-name
    /// inference, per-member property mappings), which is the hardest capability of the legacy Utf8Json engine to
    /// reproduce, and that the migrated type-level converters are reached through the serializer.
    /// </summary>
    public class SystemTextJsonHighLevelSerializerTests
    {
        [U]
        public async Task SerializersStreamLargeResponsesWithoutAllocatingTheBody()
        {
            const int bodySize = 8 * 1024 * 1024;
            foreach (var serializer in Serializers())
            {
                // Warm up the contract before measuring. The generated body is large, but the result is small.
                using var warmup = new ResponseStream("42", 0, "");
                serializer.Deserialize<int>(warmup).Should().Be(42);

                using var sync = new ResponseStream("42", bodySize, "");
                var before = GC.GetAllocatedBytesForCurrentThread();
                var syncResult = serializer.Deserialize(typeof(int), sync);
                var syncAllocated = GC.GetAllocatedBytesForCurrentThread() - before;

                using var asyncStream = new ResponseStream("42", bodySize, "");
                before = GC.GetAllocatedBytesForCurrentThread();
                // The synthetic stream completes its reads inline, so the allocation measurement stays on this thread.
                var asyncResult = await serializer.DeserializeAsync<int>(asyncStream);
                var asyncAllocated = GC.GetAllocatedBytesForCurrentThread() - before;

                syncResult.Should().Be(42);
                asyncResult.Should().Be(42);
                syncAllocated.Should().BeLessThan(bodySize / 4);
                asyncAllocated.Should().BeLessThan(bodySize / 4);
                sync.LargestRead.Should().BeLessThan(64 * 1024);
                asyncStream.LargestRead.Should().BeLessThan(64 * 1024);
            }
        }

        [U]
        public async Task SerializersDistinguishBlankBodiesFromMalformedJson()
        {
            foreach (var serializer in Serializers())
            {
                serializer.Deserialize<string>(null).Should().BeNull();
                (await serializer.DeserializeAsync(typeof(int), Stream.Null)).Should().Be(0);

                using var empty = new ResponseStream("", 0, "");
                serializer.Deserialize(typeof(string), empty).Should().BeNull();

                using var blank = new ResponseStream("\t\r\n", 128 * 1024, "");
                (await serializer.DeserializeAsync<int>(blank)).Should().Be(0);

                using var padded = new ResponseStream("", 128 * 1024, "42");
                serializer.Deserialize<int>(padded).Should().Be(42);

                using var malformed = new ResponseStream("", 32 * 1024, "[");
                Func<Task> deserializeMalformed = () => serializer.DeserializeAsync(typeof(int[]), malformed);
                await deserializeMalformed.Should().ThrowAsync<JsonException>();

                using var canceled = new ResponseStream("", 128 * 1024, "");
                Func<Task> deserializeCanceled = () => serializer.DeserializeAsync<int>(canceled, new CancellationToken(true));
                await deserializeCanceled.Should().ThrowAsync<OperationCanceledException>();
            }
        }

        [U]
        public async Task RuntimeTypeOverloadsRejectNullType()
        {
            foreach (var serializer in Serializers())
            {
                using var sync = new ResponseStream("42", 0, "");
                Action deserialize = () => serializer.Deserialize(null, sync);
                deserialize.Should().Throw<ArgumentNullException>().WithParameterName("type");

                using var asyncStream = new ResponseStream("42", 0, "");
                Func<Task> deserializeAsync = () => serializer.DeserializeAsync(null, asyncStream);
                (await deserializeAsync.Should().ThrowAsync<ArgumentNullException>()).WithParameterName("type");
            }
        }

        [U]
        public async Task SerializersReturnDefaultForBlankBodiesWithInvalidMetadata()
        {
            foreach (var serializer in Serializers())
            {
                using var empty = new ResponseStream("", 0, "");
                serializer.Deserialize(typeof(InvalidConverterModel), empty).Should().BeNull();

                using var blank = new ResponseStream("\t\r\n", 16 * 1024, "");
                serializer.Deserialize<InvalidConverterModel>(blank).Should().BeNull();

                using var emptyAsync = new ResponseStream("", 0, "");
                (await serializer.DeserializeAsync<InvalidConverterModel>(emptyAsync)).Should().BeNull();

                using var blankAsync = new ResponseStream("\t\r\n", 16 * 1024, "");
                (await serializer.DeserializeAsync(typeof(InvalidConverterModel), blankAsync)).Should().BeNull();

                using var nonempty = new ResponseStream("", 16 * 1024, "{}");
                Action deserialize = () => serializer.Deserialize<InvalidConverterModel>(nonempty);
                deserialize.Should().Throw<InvalidOperationException>();

                using var nonemptyAsync = new ResponseStream("", 16 * 1024, "{}");
                Func<Task> deserializeAsync = () => serializer.DeserializeAsync<InvalidConverterModel>(nonemptyAsync);
                await deserializeAsync.Should().ThrowAsync<InvalidOperationException>();
            }
        }

        [System.Text.Json.Serialization.JsonConverter(typeof(object))]
        private sealed class InvalidConverterModel { }

        private static IOpenSearchSerializer[] Serializers() =>
            new IOpenSearchSerializer[]
            {
                SystemTextJsonSerializer.Instance,
                new SystemTextJsonHighLevelSerializer(new ConnectionSettings())
            };

        // A non-seekable stream that generates padding without allocating an input buffer.
        private sealed class ResponseStream : Stream
        {
            private readonly byte[] _prefix;
            private readonly byte[] _suffix;
            private int _padding;
            private int _position;

            internal ResponseStream(string prefix, int padding, string suffix)
            {
                _prefix = Encoding.UTF8.GetBytes(prefix);
                _padding = padding;
                _suffix = Encoding.UTF8.GetBytes(suffix);
            }

            internal int LargestRead { get; private set; }
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

            public override int Read(Span<byte> buffer)
            {
                LargestRead = Math.Max(LargestRead, buffer.Length);
                if (_position < _prefix.Length)
                {
                    var count = Math.Min(buffer.Length, _prefix.Length - _position);
                    _prefix.AsSpan(_position, count).CopyTo(buffer);
                    _position += count;
                    return count;
                }

                if (_padding > 0)
                {
                    var count = Math.Min(buffer.Length, _padding);
                    buffer.Slice(0, count).Fill((byte)' ');
                    _padding -= count;
                    return count;
                }

                var offset = _position - _prefix.Length;
                var remaining = Math.Min(buffer.Length, _suffix.Length - offset);
                _suffix.AsSpan(offset, remaining).CopyTo(buffer);
                _position += remaining;
                return remaining;
            }

            public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return new ValueTask<int>(Read(buffer.Span));
            }

            public override void Flush() => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }

        public class Doc
        {
            public string FirstName { get; set; }
            public int ItemCount { get; set; }
        }

        private static string Serialize<T>(IOpenSearchSerializer serializer, T value)
        {
            using var ms = new MemoryStream();
            serializer.Serialize(value, ms);
            return Encoding.UTF8.GetString(ms.ToArray());
        }

        [U]
        public void UsesDefaultCamelCaseFieldInference()
        {
            var settings = new ConnectionSettings(); // default DefaultFieldNameInferrer = camelCase
            var serializer = new SystemTextJsonHighLevelSerializer(settings);

            var json = Serialize(serializer, new Doc { FirstName = "bob", ItemCount = 3 });

            json.Should().Contain(@"""firstName"":""bob""");
            json.Should().Contain(@"""itemCount"":3");
        }

        [U]
        public void HonoursExplicitDataMemberName_OnNonDataContractType()
        {
            // AliasAddOperation is a plain class (no [InterfaceDataContract]) whose members carry explicit
            // [DataMember(Name="is_write_index")] etc. The resolver must honour those snake_case names rather than
            // camelCasing the CLR names — otherwise the wire format silently diverges from the legacy engine.
            var serializer = new SystemTextJsonHighLevelSerializer(new ConnectionSettings());
            var json = Serialize(serializer, new AliasAddOperation { Alias = "a", IsWriteIndex = true });

            json.Should().Contain(@"""is_write_index"":true");
            json.Should().NotContain("isWriteIndex");
        }

        [U]
        public void HonoursCustomFieldNameInferrer()
        {
            // Prove the resolver is driven by runtime settings: switch inference to UPPER-case.
            var settings = new ConnectionSettings().DefaultFieldNameInferrer(f => f.ToUpperInvariant());
            var serializer = new SystemTextJsonHighLevelSerializer(settings);

            var json = Serialize(serializer, new Doc { FirstName = "bob", ItemCount = 3 });

            json.Should().Contain(@"""FIRSTNAME"":""bob""");
            json.Should().Contain(@"""ITEMCOUNT"":3");
        }

        [U]
        public void RoundTrips()
        {
            var settings = new ConnectionSettings();
            var serializer = new SystemTextJsonHighLevelSerializer(settings);

            var json = Serialize(serializer, new Doc { FirstName = "alice", ItemCount = 7 });
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(json));
            var back = serializer.Deserialize<Doc>(ms);

            back.FirstName.Should().Be("alice");
            back.ItemCount.Should().Be(7);
        }

        [U]
        public void ReadAs_DeserializesInterfaceAsConcreteType()
        {
            // ITextIndexPrefixes is marked [ReadAs(typeof(TextIndexPrefixes))]; deserializing the interface must
            // produce the concrete TextIndexPrefixes via ReadAsConverterFactory.
            var settings = new ConnectionSettings();
            var serializer = new SystemTextJsonHighLevelSerializer(settings);

            // Field names come from [DataMember(Name=...)] on the interface: min_chars / max_chars.
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(@"{""min_chars"":2,""max_chars"":5}"));
            var result = serializer.Deserialize<ITextIndexPrefixes>(ms);

            result.Should().BeOfType<TextIndexPrefixes>();
            result.MinCharacters.Should().Be(2);
            result.MaxCharacters.Should().Be(5);
        }

        // The following tests verify the migrated type-level converters are actually reached *through the serializer*
        // (registered in options.Converters), not just when instantiated directly.

        private static string Serialize<T>(T value)
        {
            var serializer = new SystemTextJsonHighLevelSerializer(new ConnectionSettings());
            return Serialize(serializer, value);
        }

        private static T RoundTrip<T>(T value)
        {
            var serializer = new SystemTextJsonHighLevelSerializer(new ConnectionSettings());
            var json = Serialize(serializer, value);
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(json));
            return serializer.Deserialize<T>(ms);
        }

        [U]
        public void StatelessConverter_Time_IsReachedThroughSerializer()
        {
            // Time serializes to a compact unit string (e.g. "7d") via the registered TimeConverter.
            Serialize<Time>("7d").Should().Contain("7d");
            var back = RoundTrip<Time>("7d");
            back.Factor.Should().Be(7);
            back.Interval.Should().Be(TimeUnit.Days);
        }

        [U]
        public void StatelessConverter_Distance_IsReachedThroughSerializer()
        {
            Serialize<Distance>("10m").Should().Contain("10m");
            var back = RoundTrip<Distance>("10m");
            back.Precision.Should().Be(10);
            back.Unit.Should().Be(DistanceUnit.Meters);
        }

        [U]
        public void SettingsAwareConverter_IndexName_UsesInferrer() =>
            // IndexName is resolved through the settings Inferrer and serialized as a bare string by IndexNameConverter.
            Serialize<IndexName>("my-index").Should().Be(@"""my-index""");

        [U]
        public void SettingsAwareConverter_Indices_SerializedByMultiSyntaxConverter()
        {
            // The type-level default for Indices is IndicesMultiSyntaxConverter: multiple indices join as a CSV string.
            Indices indices = Indices.Index("a", "b");
            Serialize(indices).Should().Be(@"""a,b""");
        }

        // The FieldNameQueryConverterFactory unblocks field-name queries ({ "field": { <body> } }). These prove the
        // factory constructs the right converter per interface and that it is reached through the serializer.

        [U]
        public void FieldNameQueryFactory_MatchQuery_WrapsInFieldObject()
        {
            IMatchQuery query = new MatchQuery { Field = "message", Query = "hello world" };
            var json = Serialize<IMatchQuery>(query);
            // Wrapped as { "message": { "query": "hello world" } } — the field key is the outer property.
            json.Should().Contain(@"""message""").And.Contain(@"""query"":""hello world""");
        }

        [U]
        public void FieldNameQueryFactory_TermQuery_RoundTrips()
        {
            ITermQuery query = new TermQuery { Field = "status", Value = "active" };
            var json = Serialize<ITermQuery>(query);
            json.Should().Contain(@"""status""").And.Contain(@"""active""");

            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(json));
            var back = new SystemTextJsonHighLevelSerializer(new ConnectionSettings()).Deserialize<ITermQuery>(ms);
            back.Should().NotBeNull();
            // The factory correctly unwraps the field name from the outer object.
            back.Field.Name.Should().Be("status");
            // NOTE: TermQuery.Value is object-typed; under STJ an object property deserializes to a JsonElement
            // rather than a boxed string (a known STJ-vs-Utf8Json difference, tracked separately). Assert on the
            // string form so this test stays focused on the factory's field-wrapping responsibility.
            back.Value.ToString().Should().Be("active");
        }
    }
}
