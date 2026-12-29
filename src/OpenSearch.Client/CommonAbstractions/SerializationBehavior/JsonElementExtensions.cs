/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System;
using System.Text;
using System.Text.Json;

namespace OpenSearch.Client
{
    internal static class JsonElementExtensions
    {
        private delegate ReadOnlySpan<byte> RawValueAccessor(JsonElement element);

        // Bind the public System.Text.Json 10 API once when available. The client still targets
        // System.Text.Json 8, which only exposes the original JSON as a string.
        private static readonly RawValueAccessor GetRawValue = (RawValueAccessor)typeof(JsonElement).Assembly
            .GetType("System.Runtime.InteropServices.JsonMarshal")
            ?.GetMethod("GetRawUtf8Value", new[] { typeof(JsonElement) })
            ?.CreateDelegate(typeof(RawValueAccessor));

        // The span belongs to the document. Lazy values must survive its disposal.
        internal static byte[] GetRawUtf8Bytes(this JsonElement element) =>
            GetRawValue != null ? GetRawValue(element).ToArray() : Encoding.UTF8.GetBytes(element.GetRawText());
    }
}
