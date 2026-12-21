/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using OpenSearch.Net.Utf8Json;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace OpenSearch.Client
{
    // Carries the array form through the existing IFieldCollapse.InnerHits contract.
    internal sealed class CollapseInnerHits : InnerHits
    {
        private CollapseInnerHits(IReadOnlyCollection<IInnerHits> definitions) => Definitions = definitions;

        internal IReadOnlyCollection<IInnerHits> Definitions { get; }

        internal static CollapseInnerHits FromDefinitions(IReadOnlyCollection<IInnerHits> definitions) =>
            definitions is { Count: > 0 } ? new CollapseInnerHits(definitions) : null;
    }

    internal sealed class CollapseInnerHitsFormatter : IJsonFormatter<IInnerHits>
    {
        public IInnerHits Deserialize(ref JsonReader reader, IJsonFormatterResolver resolver) =>
            reader.GetCurrentJsonToken() == JsonToken.BeginArray
                ? CollapseInnerHits.FromDefinitions(resolver.GetFormatter<IInnerHits[]>().Deserialize(ref reader, resolver))
                : resolver.GetFormatter<IInnerHits>().Deserialize(ref reader, resolver);

        public void Serialize(ref JsonWriter writer, IInnerHits value, IJsonFormatterResolver resolver)
        {
            if (value is CollapseInnerHits multiple)
                resolver.GetFormatter<IReadOnlyCollection<IInnerHits>>().Serialize(ref writer, multiple.Definitions, resolver);
            else
                resolver.GetFormatter<IInnerHits>().Serialize(ref writer, value, resolver);
        }
    }

    internal sealed class CollapseInnerHitsConverter : JsonConverter<IInnerHits>
    {
        public override IInnerHits Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.StartArray
                ? CollapseInnerHits.FromDefinitions(JsonSerializer.Deserialize<IInnerHits[]>(ref reader, options))
                : JsonSerializer.Deserialize<IInnerHits>(ref reader, options);

        public override void Write(Utf8JsonWriter writer, IInnerHits value, JsonSerializerOptions options)
        {
            if (value is CollapseInnerHits multiple)
                JsonSerializer.Serialize(writer, multiple.Definitions, options);
            else
                JsonSerializer.Serialize(writer, value, options);
        }
    }
}
