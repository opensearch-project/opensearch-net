using System.Runtime.Serialization;
/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using FluentAssertions;
using OpenSearch.Client;
using OpenSearch.OpenSearch.Xunit.XunitPlumbing;
using Tests.Core.Serialization;
using static Tests.Core.Serialization.SerializationTestHelper;

namespace Tests.SearchRelevance
{
    /// <summary>
    /// Round-trip serialization tests for a representative sample of generated search_relevance
    /// namespace types, covering three shapes specific to this namespace: (1) a request whose wire
    /// properties are camelCase rather than the snake_case used elsewhere in the spec, (2) the
    /// discriminated <c>PutExperimentsRequest</c>/<c>PutJudgmentsRequest</c> bodies (a <c>oneOf</c> with a
    /// <c>type</c> discriminator, one generated type per variant — see
    /// <c>OperationModel.TryBuildDiscriminatedBody</c>), and (3) a list-endpoint response that
    /// reuses the shared <c>_core.search___SearchResult</c> envelope from outside the
    /// search_relevance namespace.
    /// </summary>
    public class SearchRelevanceGeneratedSerializationTests
    {
        /// <summary>
        /// Test 1: <c>search_relevance.put_search_configurations</c> request with camelCase wire
        /// names (<c>searchPipeline</c>). Verifies that <c>NamingConventions.ToPascal</c> splits
        /// camelCase word boundaries correctly (<c>SearchPipeline</c>, not the pre-fix
        /// <c>Searchpipeline</c>).
        /// </summary>
        [U]
        public void PutSearchConfigurationsRequest_CamelCaseWireNames_SerializeCorrectly()
        {
            var expectedJson = new
            {
                name = "baseline",
                query = "{\"match\":{\"title\":\"%SearchText%\"}}",
                index = "ecommerce",
                searchPipeline = "my-pipeline",
            };

            var request = new PutSearchConfigurationsRequest
            {
                Name = "baseline",
                Query = "{\"match\":{\"title\":\"%SearchText%\"}}",
                Index = "ecommerce",
                SearchPipeline = "my-pipeline",
            };

            Expect(expectedJson).FromRequest(c => c.SearchRelevance.PutSearchConfigurations(request));
        }

        /// <summary>
        /// Test 2: <c>PutExperimentsRequest</c> has a <c>oneOf</c> body discriminated by <c>type</c>. The body is one
        /// generated variant type; its wire form is flat, with the fields of the shared base schema, the variant's
        /// own fields and the constant discriminator.
        /// </summary>
        [U]
        public void PutExperimentsRequest_DiscriminatedBody_SerializesFlat()
        {
            var expectedJson = new
            {
                querySetId = "qs-1",
                searchConfigurationList = new[] { "config-a", "config-b" },
                judgmentList = new[] { "judg-1" },
                size = 10,
                type = "POINTWISE_EVALUATION",
            };

            var request = new PutExperimentsRequest
            {
                Body = new PutPointwiseExperimentRequest
                {
                    QuerySetId = "qs-1",
                    SearchConfigurationList = new[] { "config-a", "config-b" },
                    JudgmentList = new[] { "judg-1" },
                    Size = 10,
                },
            };

            Expect(expectedJson).FromRequest(c => c.SearchRelevance.PutExperiments(request));
        }

        [U]
        public void PutExperimentsDescriptor_VariantSelector_SerializesDiscriminator()
        {
            var expectedJson = new
            {
                querySetId = "qs-1",
                searchConfigurationList = new[] { "config-a" },
                size = 5,
                type = "PAIRWISE_COMPARISON",
            };

            Expect(expectedJson).FromRequest(c => c.SearchRelevance.PutExperiments(d => d
                .PutPairwiseExperiment(e => e
                    .QuerySetId("qs-1")
                    .SearchConfigurationList(new[] { "config-a" })
                    .Size(5))));
        }

        [U]
        public void PutExperimentsRequestBody_Deserializes_ToVariantByDiscriminator()
        {
            const string json = """
                {"type":"HYBRID_OPTIMIZER","querySetId":"qs-1","searchConfigurationList":["a"],"size":3,"judgmentList":["j"]}
                """;

            var body = Expect(json).NoRoundTrip().DeserializesTo<IPutExperimentsRequestBody>();

            var hybrid = body.Should().BeOfType<PutHybridOptimizerExperimentRequest>().Subject;
            hybrid.Type.Should().Be("HYBRID_OPTIMIZER");
            hybrid.QuerySetId.Should().Be("qs-1");
            hybrid.Size.Should().Be(3);
            hybrid.JudgmentList.Should().Equal("j");
        }

        [U]
        public void PutExperimentsRequest_UnknownBodyType_SerializesRuntimeObject()
        {
            var expectedJson = new { type = "CUSTOM", foo = "bar" };

            var request = new PutExperimentsRequest { Body = new CustomExperimentBody { Foo = "bar" } };

            Expect(expectedJson).FromRequest(c => c.SearchRelevance.PutExperiments(request));
        }

        private class CustomExperimentBody : IPutExperimentsRequestBody
        {
            [DataMember(Name = "type")] public string Type => "CUSTOM";
            [DataMember(Name = "foo")] public string Foo { get; set; }
        }

        [U]
        public void PutJudgmentsRequest_DiscriminatedBody_KeepsBaseSchemaFields()
        {
            var expectedJson = new
            {
                name = "my-judgments",
                description = "from llm",
                modelId = "model-1",
                type = "LLM_JUDGMENT",
            };

            var request = new PutJudgmentsRequest
            {
                Body = new PutLLMJudgmentsRequest { Name = "my-judgments", Description = "from llm", ModelId = "model-1" },
            };

            Expect(expectedJson).FromRequest(c => c.SearchRelevance.PutJudgments(request));
        }

        /// <summary>
        /// Test 3: <see cref="PutJudgmentsResponse"/> deserialization.
        /// Verifies the <c>judgment_id</c> field maps to its C# property via
        /// <c>[DataMember(Name=...)]</c>.
        /// </summary>
        [U]
        public void PutJudgmentsResponse_DeserializesFieldCorrectly()
        {
            const string json = @"{""judgment_id"":""j1""}";

            var response = Expect(json).NoRoundTrip().DeserializesTo<PutJudgmentsResponse>();

            response.Should().NotBeNull();
            response.JudgmentId.Should().Be("j1");
        }

        /// <summary>
        /// Test 4: <see cref="GetQuerySetsResponse"/> deserialization of the shared
        /// <c>_core.search___SearchResult</c> envelope fields that are mapped to existing OSC types
        /// (<see cref="ClusterStatistics"/> for <c>_clusters</c>, <see cref="ShardStatistics"/> for
        /// <c>_shards</c>) — see <c>ModelOverridesBase.GlobalMappedTypes</c>.
        /// </summary>
        [U]
        public void GetQuerySetsResponse_DeserializesSharedEnvelopeFields()
        {
            const string json = @"{
				""took"":5,
				""timed_out"":false,
				""_shards"":{""total"":1,""successful"":1,""failed"":0},
				""_clusters"":{""total"":1,""successful"":1,""skipped"":0}
			}";

            var response = Expect(json).NoRoundTrip().DeserializesTo<GetQuerySetsResponse>();

            response.Should().NotBeNull();
            response.Took.Should().Be(5);
            response.TimedOut.Should().Be(false);
            response.Shards.Total.Should().Be(1);
            response.Clusters.Total.Should().Be(1);
        }
    }
}
