/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace OpenSearch.Net
{
    internal static class SystemTextJsonStreamDeserializer
    {
        internal static T Deserialize<T>(Stream stream, JsonSerializerOptions options) =>
            Deserialize<T>(stream, options, null);

        internal static object Deserialize(Type type, Stream stream, JsonSerializerOptions options) =>
            Deserialize<object>(stream, options, type);

        private static T Deserialize<T>(Stream stream, JsonSerializerOptions options, Type runtimeType)
        {
            if (stream == null || stream == Stream.Null)
                return DefaultValue<T>(runtimeType);

            var response = new BlankTrackingStream(stream);
            try
            {
                return runtimeType == null
                    ? JsonSerializer.Deserialize<T>(response, options)
                    : (T)JsonSerializer.Deserialize(response, runtimeType, options);
            }
            catch (JsonException) when (response.IsBlank)
            {
                return DefaultValue<T>(runtimeType);
            }
        }

        internal static Task<T> DeserializeAsync<T>(
            Stream stream, JsonSerializerOptions options, CancellationToken cancellationToken) =>
            DeserializeAsync<T>(stream, options, cancellationToken, null);

        internal static Task<object> DeserializeAsync(
            Type type, Stream stream, JsonSerializerOptions options, CancellationToken cancellationToken) =>
            DeserializeAsync<object>(stream, options, cancellationToken, type);

        private static async Task<T> DeserializeAsync<T>(
            Stream stream, JsonSerializerOptions options, CancellationToken cancellationToken, Type runtimeType)
        {
            if (stream == null || stream == Stream.Null)
                return DefaultValue<T>(runtimeType);

            var response = new BlankTrackingStream(stream);
            try
            {
                return runtimeType == null
                    ? await JsonSerializer.DeserializeAsync<T>(response, options, cancellationToken).ConfigureAwait(false)
                    : (T)await JsonSerializer.DeserializeAsync(response, runtimeType, options, cancellationToken).ConfigureAwait(false);
            }
            catch (JsonException) when (response.IsBlank)
            {
                return DefaultValue<T>(runtimeType);
            }
        }

        private static T DefaultValue<T>(Type runtimeType) =>
            runtimeType?.IsValueType == true ? (T)Activator.CreateInstance(runtimeType) : default;

        // Ping and other bodyless responses return default. Track JSON whitespace until EOF or the first
        // non-whitespace byte so malformed JSON still throws without relying on exception messages.
        private sealed class BlankTrackingStream : Stream
        {
            private readonly Stream _stream;
            private bool _hasContent;
            private bool _endOfStream;

            internal BlankTrackingStream(Stream stream) => _stream = stream;

            internal bool IsBlank => _endOfStream && !_hasContent;

            public override bool CanRead => _stream.CanRead;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override int Read(byte[] buffer, int offset, int count) =>
                TrackRead(buffer.AsSpan(offset, _stream.Read(buffer, offset, count)), count);

            public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                var read = await _stream.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
                return TrackRead(buffer.AsSpan(offset, read), count);
            }

#if !NETSTANDARD2_0
            public override int Read(Span<byte> buffer) =>
                TrackRead(buffer.Slice(0, _stream.Read(buffer)), buffer.Length);

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                var read = await _stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false);
                return TrackRead(buffer.Span.Slice(0, read), buffer.Length);
            }
#endif

            private int TrackRead(ReadOnlySpan<byte> bytes, int requested)
            {
                if (bytes.IsEmpty && requested > 0)
                    _endOfStream = true;

                if (!_hasContent)
                {
                    foreach (var value in bytes)
                    {
                        if (value != ' ' && value != '\t' && value != '\r' && value != '\n')
                        {
                            _hasContent = true;
                            break;
                        }
                    }
                }

                return bytes.Length;
            }

            public override void Flush() => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
