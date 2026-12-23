/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using FluentAssertions;
using OpenSearch.Client;
using OpenSearch.Net;
using OpenSearch.OpenSearch.Xunit.XunitPlumbing;
using Xunit;

namespace Tests.QueryDsl.Specialized.Sltr;

public class SltrQueryTests
{
    [TU]
    [InlineData(false)]
    [InlineData(true)]
    public void FluentAndInitializerHandleNullAndEmptyCollections(bool useSystemTextJson)
    {
        var serializer = Serializer(useSystemTextJson);
        QueryContainer initializer = new SltrQuery { Model = "ranker", Params = null, ActiveFeatures = null };
        var fluent = Query<object>.Sltr(q => q.Model("ranker")
            .Params((Dictionary<string, object>)null).ActiveFeatures(null));
        var nullSelector = Query<object>.Sltr(q => q.Model("ranker")
            .Params((Func<FluentDictionary<string, object>, FluentDictionary<string, object>>)null));
        const string minimal = """{"query":{"sltr":{"model":"ranker","params":{}}}}""";
        AssertJson(minimal, Serialize(initializer));
        AssertJson(minimal, Serialize(fluent));
        AssertJson(minimal, Serialize(nullSelector));

        initializer = new SltrQuery
        {
            Model = "ranker",
            ActiveFeatures = Array.Empty<string>(),
            Params = new Dictionary<string, object>()
        };
        fluent = Query<object>.Sltr(q => q.Model("ranker").Params(p => p).ActiveFeatures());
        const string emptyFeatures = """{"query":{"sltr":{"model":"ranker","params":{},"active_features":[]}}}""";
        AssertJson(emptyFeatures, Serialize(initializer));
        AssertJson(emptyFeatures, Serialize(fluent));

        initializer = new SltrQuery
        {
            Model = "ranker",
            ActiveFeatures = new[] { null, "title_query" },
            Params = new Dictionary<string, object> { ["OptionalValue"] = null }
        };
        fluent = Query<object>.Sltr(q => q.Model("ranker").ActiveFeatures(null, "title_query")
            .Params(p => p.Add("OptionalValue", null)));
        const string nullElements = """
            {"query":{"sltr":{"model":"ranker","params":{"OptionalValue":null},"active_features":["title_query"]}}}
            """;
        AssertJson(nullElements, Serialize(initializer));
        AssertJson(nullElements, Serialize(fluent));

        Query<object>.Sltr(null).Should().BeNull();
        Query<object>.Sltr(q => q.Model(null).FeatureSet("")).Should().BeNull();
        ((IQueryContainer)(QueryContainer)new SltrQuery()).IsConditionless.Should().BeTrue();

        string Serialize(QueryContainer query) => serializer.SerializeToString<ISearchRequest>(new SearchRequest<object> { Query = query });
    }

    [TU]
    [InlineData(false)]
    [InlineData(true)]
    public void SearchRequestRoundTripsModelRescoreAndFeatureSetQuery(bool useSystemTextJson)
    {
        var serializer = Serializer(useSystemTextJson);
        const string modelJson = """
            {"query":{"match_all":{}},"rescore":[{"window_size":10,"query":{"rescore_query":{"sltr":{
                "model":"ranker","params":{"SearchTerms":["rambo","rocky"],"options":{"enabled":true},"optional":null},
                "active_features":["title_query"],"cache":false
            }}}}]}
            """;
        const string featureSetJson = """
            {"query":{"sltr":{"featureset":"movies","store":"catalog","params":{},"active_features":[],"_name":"features","boost":1.5}}}
            """;

        var rescoreRequest = Deserialize(modelJson);
        var model = ((IQueryContainer)rescoreRequest.Rescore.Single().Query.Query).Sltr;
        model.Model.Should().Be("ranker");
        model.ActiveFeatures.Should().Equal("title_query");
        model.Cache.Should().BeFalse();
        model.Params.Keys.Should().BeEquivalentTo("SearchTerms", "options", "optional");
        model.Params["optional"].Should().BeNull();
        AssertJson(modelJson, serializer.SerializeToString<ISearchRequest>(rescoreRequest));
        model.Model = "new_ranker";
        model.Params["SearchTerms"] = new[] { "alien" };
        model.ActiveFeatures = new[] { "description_query" };
        model.Cache = true;
        AssertJson("""
            {"query":{"match_all":{}},"rescore":[{"window_size":10,"query":{"rescore_query":{"sltr":{
                "model":"new_ranker","params":{"SearchTerms":["alien"],"options":{"enabled":true},"optional":null},
                "active_features":["description_query"],"cache":true
            }}}}]}
            """, serializer.SerializeToString<ISearchRequest>(rescoreRequest));

        var featureSetRequest = Deserialize(featureSetJson);
        var featureSet = ((IQueryContainer)featureSetRequest.Query).Sltr;
        featureSet.FeatureSet.Should().Be("movies");
        featureSet.Store.Should().Be("catalog");
        featureSet.Name.Should().Be("features");
        featureSet.Boost.Should().Be(1.5);
        featureSet.ActiveFeatures.Should().BeEmpty();
        featureSet.Params.Should().BeEmpty();
        AssertJson(featureSetJson, serializer.SerializeToString<ISearchRequest>(featureSetRequest));
        featureSet.FeatureSet = "books";
        featureSet.Store = null;
        featureSet.Params.Add("keywords", "alien");
        AssertJson("""
            {"query":{"sltr":{"featureset":"books","params":{"keywords":"alien"},"active_features":[],"_name":"features","boost":1.5}}}
            """, serializer.SerializeToString<ISearchRequest>(featureSetRequest));

        SearchRequest<object> Deserialize(string json)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            return serializer.Deserialize<SearchRequest<object>>(stream);
        }
    }

    private static IOpenSearchSerializer Serializer(bool useSystemTextJson) =>
        new OpenSearchClient(new ConnectionSettings().UseSystemTextJson(useSystemTextJson)).RequestResponseSerializer;

    internal static void AssertJson(string expected, string actual) =>
        JsonNode.DeepEquals(JsonNode.Parse(expected), JsonNode.Parse(actual)).Should().BeTrue("the request was {0}", actual);
}
