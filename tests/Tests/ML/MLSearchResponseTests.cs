/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System;
using System.IO;
using System.Text;
using FluentAssertions;
using OpenSearch.Client;
using OpenSearch.Net;
using OpenSearch.OpenSearch.Xunit.XunitPlumbing;
using Xunit;

namespace Tests.ML
{
    /// <summary>
    /// The ML search responses inherit took, timed_out, _shards and hits from the core search result.
    /// </summary>
    public class MLSearchResponseTests
    {
        private const string SearchJson =
            "{\"took\":7,\"timed_out\":false,\"_shards\":{\"total\":3,\"successful\":3,\"skipped\":0,\"failed\":0},"
            + "\"hits\":{\"total\":{\"value\":2,\"relation\":\"eq\"},\"max_score\":1.5,\"hits\":["
            + "{\"_index\":\".plugins-ml-agent\",\"_id\":\"a1\",\"_score\":1.5,\"_seq_no\":4,\"_primary_term\":1,"
            + "\"_source\":{\"model_version\":\"3\",\"last_deployed_time\":1700000000000}}]}}";

        private const string NodeStatsJson =
            "{\"_nodes\":{\"total\":2,\"successful\":2,\"failed\":0},\"cluster_name\":\"c1\",\"nodes\":{}}";

        private static T Deserialize<T>(string json, bool useSystemTextJson)
        {
            var settings = new ConnectionSettings(new SingleNodeConnectionPool(new Uri("http://localhost:9200")))
                .UseSystemTextJson(useSystemTextJson);
            var client = new OpenSearchClient(settings);
            using var ms = new MemoryStream(Encoding.UTF8.GetBytes(json));
            return client.RequestResponseSerializer.Deserialize<T>(ms);
        }

        [TU]
        [InlineData(false)]
        [InlineData(true)]
        public void SearchAgentsResponseReadsTheCoreSearchResultAndTypedHits(bool useSystemTextJson)
        {
            var response = Deserialize<SearchAgentsResponse>(SearchJson, useSystemTextJson);

            response.Took.Should().Be(7);
            response.TimedOut.Should().BeFalse();
            response.Shards.Total.Should().Be(3);
            response.Hits.Total.Value.Should().Be(2);
            response.Hits.MaxScore.Should().Be(1.5);
            response.Hits.Hits.Should().ContainSingle();
            var hit = response.Hits.Hits.GetEnumerator();
            hit.MoveNext();
            hit.Current.Id.Should().Be("a1");
            hit.Current.Index.Should().Be(".plugins-ml-agent");
            hit.Current.SequenceNumber.Should().Be(4);
            hit.Current.Source.ModelVersion.Should().Be("3");
        }

        [TU]
        [InlineData(false)]
        [InlineData(true)]
        public void SearchModelGroupsResponseReadsTheCoreSearchResultAndTypedHits(bool useSystemTextJson)
        {
            var response = Deserialize<SearchModelGroupsResponse>(SearchJson, useSystemTextJson);

            response.Took.Should().Be(7);
            response.Shards.Successful.Should().Be(3);
            response.Hits.Total.Value.Should().Be(2);
        }

        [TU]
        [InlineData(false)]
        [InlineData(true)]
        public void NodeStatsResponseKeepsTheBaseClassNodeStatistics(bool useSystemTextJson)
        {
            var response = Deserialize<GetNodeStatsResponse>(NodeStatsJson, useSystemTextJson);

            response.NodeStatistics.Total.Should().Be(2);
            response.ClusterName.ToString().Should().Be("c1");
        }
    }
}
