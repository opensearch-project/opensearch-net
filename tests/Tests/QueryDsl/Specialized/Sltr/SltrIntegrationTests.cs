/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System.Linq;
using System.Text;
using FluentAssertions;
using OpenSearch.Client;
using OpenSearch.Net;
using OpenSearch.OpenSearch.Xunit.XunitPlumbing;
using Tests.Core.Extensions;
using Tests.Core.ManagedOpenSearch.Clusters;

namespace Tests.QueryDsl.Specialized.Sltr;

[SkipVersion("<2.19.0", "Learning to Rank is bundled starting in OpenSearch 2.19")]
public class SltrIntegrationTests(WritableCluster cluster) : IClusterFixture<WritableCluster>
{
    private const string Index = "sltr-integration-documents";
    private const string Store = "sltr-integration";

    [I]
    public void RescoresHitsUsingAStoredModel()
    {
        var client = cluster.Client;
        var storeResponse = client.Http.Put<StringResponse>($"/_ltr/{Store}");
        storeResponse.Success.Should().BeTrue(storeResponse.DebugInformation);
        var modelResponse = client.Http.Put<StringResponse>($"/_ltr/{Store}/_model/ranker", r => r.Body("""
            {
              "model": {
                "feature_set": {
                  "name": "titles",
                  "features": [{
                    "name": "title_query",
                    "params": ["keywords"],
                    "template": {"constant_score":{"filter":{"term":{"title.keyword":"{{keywords}}"}}}}
                  }]
                },
                "model": {"type":"model/linear","definition":{"title_query":2}}
              }
            }
            """));
        modelResponse.Success.Should().BeTrue(modelResponse.DebugInformation);

        client.Indices.Create(Index, i => i.Settings(s => s.NumberOfShards(1).NumberOfReplicas(0))).ShouldBeValid();
        client.Index(new Movie { Title = "rocky" }, i => i.Index(Index).Id("other").Refresh(Refresh.True)).ShouldBeValid();
        client.Index(new Movie { Title = "rambo" }, i => i.Index(Index).Id("preferred").Refresh(Refresh.True)).ShouldBeValid();

        var response = client.Search<Movie>(s => s.Index(Index)
            .RequestConfiguration(r => r.DisableDirectStreaming())
            .Query(q => q.MatchAll())
            .Rescore(r => r.Rescore(rs => rs.WindowSize(10).RescoreQuery(rq => rq.Query(q => q
                .Sltr(ltr => ltr.Model("ranker").Store(Store).Params(p => p.Add("keywords", "rambo"))
                    .ActiveFeatures("title_query").Cache(false)))))));

        response.ShouldBeValid();
        response.Hits.Select(hit => hit.Id).Should().Equal("preferred", "other");
        response.Hits.Select(hit => hit.Score).Should().Equal(3d, 1d);
        SltrQueryTests.AssertJson("""
            {"query":{"match_all":{}},"rescore":[{"window_size":10,"query":{"rescore_query":{"sltr":{
                "model":"ranker","store":"sltr-integration","params":{"keywords":"rambo"},"active_features":["title_query"],"cache":false
            }}}}]}
            """, Encoding.UTF8.GetString(response.ApiCall.RequestBodyInBytes));
    }

    public class Movie
    {
        public string Title { get; set; }
    }
}
