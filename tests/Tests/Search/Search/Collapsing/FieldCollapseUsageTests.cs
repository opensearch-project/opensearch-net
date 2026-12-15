/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/
/*
* Modifications Copyright OpenSearch Contributors. See
* GitHub history for details.
*
*  Licensed to Elasticsearch B.V. under one or more contributor
*  license agreements. See the NOTICE file distributed with
*  this work for additional information regarding copyright
*  ownership. Elasticsearch B.V. licenses this file to you under
*  the Apache License, Version 2.0 (the "License"); you may
*  not use this file except in compliance with the License.
*  You may obtain a copy of the License at
*
* 	http://www.apache.org/licenses/LICENSE-2.0
*
*  Unless required by applicable law or agreed to in writing,
*  software distributed under the License is distributed on an
*  "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
*  KIND, either express or implied.  See the License for the
*  specific language governing permissions and limitations
*  under the License.
*/

using System;
using System.IO;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using OpenSearch.Client;
using OpenSearch.Net;
using OpenSearch.OpenSearch.Xunit.XunitPlumbing;
using Tests.Core.Client;
using Tests.Core.Extensions;
using Tests.Core.ManagedOpenSearch.Clusters;
using Tests.Core.ManagedOpenSearch.NodeSeeders;
using Tests.Domain;
using Tests.Framework.EndpointTests.TestState;
using static OpenSearch.Client.Infer;

namespace Tests.Search.Search.Collapsing
{
    public class FieldCollapseSerializationTests
    {
        private static IOpenSearchSerializer Serializer => TestClient.Default.RequestResponseSerializer;

        [U]
        public void MultipleInnerHitsSerializeAsAnArray()
        {
            var fluent = new SearchDescriptor<Project>().Collapse(c => c
                .Field(p => p.State)
                .InnerHitsMany(i => i.Name("first").Size(1), i => i.Name("second").Size(2)));

            var initializer = new SearchRequest<Project>
            {
                Collapse = new FieldCollapse
                {
                    Field = Field<Project>(p => p.State),
                    InnerHitsDefinitions = new IInnerHits[]
                    {
                        new InnerHits { Name = "first", Size = 1 },
                        new InnerHits { Name = "second", Size = 2 }
                    }
                }
            };

            AssertMultipleInnerHitsJson(fluent);
            AssertMultipleInnerHitsJson(initializer);
        }

        [U]
        public void MultipleInnerHitsDeserializeFromAnArray()
        {
            var request = DeserializeSearch("{\"collapse\":{\"field\":\"state\",\"inner_hits\":[{\"name\":\"first\",\"size\":1},{\"name\":\"second\",\"size\":2}]}}");

            var definitions = request.Collapse.Should().BeOfType<FieldCollapse>().Subject.InnerHitsDefinitions;
            definitions.Should().SatisfyRespectively(
                first => { first.Name.Should().Be("first"); first.Size.Should().Be(1); },
                second => { second.Name.Should().Be("second"); second.Size.Should().Be(2); });
        }

        [U]
        public void EmptyInnerHitsDefinitionsClearInnerHits()
        {
            var fluent = new SearchDescriptor<Project>().Collapse(c => c
                .Field(p => p.State)
                .InnerHits(i => i.Name("previous"))
                .InnerHitsMany());

            var initializer = new SearchRequest<Project>
            {
                Collapse = new FieldCollapse
                {
                    Field = Field<Project>(p => p.State),
                    InnerHits = new InnerHits { Name = "previous" },
                    InnerHitsDefinitions = Array.Empty<IInnerHits>()
                }
            };

            var deserialized = DeserializeSearch("{\"collapse\":{\"field\":\"state\",\"inner_hits\":[]}}");

            foreach (var request in new ISearchRequest[] { fluent, initializer, deserialized })
            {
                request.Collapse.InnerHits.Should().BeNull();
                using var json = JsonDocument.Parse(Serializer.SerializeToString(request));
                json.RootElement.GetProperty("collapse").TryGetProperty("inner_hits", out _).Should().BeFalse();
            }
        }

        [U]
        public void NullInnerHitSelectorThrowsArgumentNullException()
        {
            var descriptor = new FieldCollapseDescriptor<Project>();
            Action configure = () => descriptor.InnerHitsMany(i => i.Name("first"), null);

            configure.Should().Throw<ArgumentNullException>().WithParameterName("selectors");
        }

        [U]
        public void SingleInnerHitSerializesAsAnObject()
        {
            var fluent = new SearchDescriptor<Project>().Collapse(c => c
                .Field(p => p.State)
                .InnerHits(i => i.Name("single").Size(1)));

            var initializer = new SearchRequest<Project>
            {
                Collapse = new FieldCollapse
                {
                    Field = Field<Project>(p => p.State),
                    InnerHits = new InnerHits { Name = "single", Size = 1 }
                }
            };

            foreach (var request in new ISearchRequest[] { fluent, initializer })
            {
                using var json = JsonDocument.Parse(Serializer.SerializeToString(request));
                var innerHit = json.RootElement.GetProperty("collapse").GetProperty("inner_hits");
                innerHit.GetProperty("name").GetString().Should().Be("single");
                innerHit.GetProperty("size").GetInt32().Should().Be(1);
            }
        }

        [U]
        public void SingleInnerHitDeserializesFromAnObject()
        {
            var request = DeserializeSearch("{\"collapse\":{\"field\":\"state\",\"inner_hits\":{\"name\":\"single\",\"size\":1}}}");

            request.Collapse.InnerHits.Name.Should().Be("single");
            request.Collapse.InnerHits.Size.Should().Be(1);
        }

        [U]
        public void CustomFieldCollapseSerializesItsSingleInnerHit()
        {
            var request = new SearchRequest<Project>
            {
                Collapse = new CustomFieldCollapse
                {
                    Field = "state",
                    InnerHits = new InnerHits { Name = "custom", Size = 2 }
                }
            };

            using var json = JsonDocument.Parse(Serializer.SerializeToString<ISearchRequest>(request));
            var innerHit = json.RootElement.GetProperty("collapse").GetProperty("inner_hits");
            innerHit.GetProperty("name").GetString().Should().Be("custom");
            innerHit.GetProperty("size").GetInt32().Should().Be(2);
        }

        private sealed class CustomFieldCollapse : IFieldCollapse
        {
            public Field Field { get; set; }
            public IInnerHits InnerHits { get; set; }
            public int? MaxConcurrentGroupSearches { get; set; }
        }

        private static SearchRequest DeserializeSearch(string json)
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
            return Serializer.Deserialize<SearchRequest>(stream);
        }

        private static void AssertMultipleInnerHitsJson(ISearchRequest request)
        {
            using var json = JsonDocument.Parse(Serializer.SerializeToString(request));
            var collapse = json.RootElement.GetProperty("collapse");
            collapse.GetProperty("field").GetString().Should().Be("state");
            var innerHits = collapse.GetProperty("inner_hits");
            innerHits.GetArrayLength().Should().Be(2);
            innerHits[0].GetProperty("name").GetString().Should().Be("first");
            innerHits[0].GetProperty("size").GetInt32().Should().Be(1);
            innerHits[1].GetProperty("name").GetString().Should().Be("second");
            innerHits[1].GetProperty("size").GetInt32().Should().Be(2);
        }
    }

    public class FieldCollapseUsageTests : SearchUsageTestBase
    {
        public FieldCollapseUsageTests(ReadOnlyCluster cluster, EndpointUsage usage) : base(cluster, usage) { }

        protected override object ExpectJson => new
        {
            collapse = new
            {
                field = "state",
                max_concurrent_group_searches = 1000,
                inner_hits = new
                {
                    from = 1,
                    name = "stateofbeing",
                    size = 5
                }
            }
        };

        protected override Func<SearchDescriptor<Project>, ISearchRequest> Fluent => s => s
            .Index(DefaultSeeder.ProjectsAliasFilter)
            .Collapse(c => c
                .Field(f => f.State)
                .MaxConcurrentGroupSearches(1000)
                .InnerHits(i => i
                    .Name(nameof(StateOfBeing).ToLowerInvariant())
                    .Size(5)
                    .From(1)
                )
            );

        protected override SearchRequest<Project> Initializer => new SearchRequest<Project>(DefaultSeeder.ProjectsAliasFilter)
        {
            Collapse = new FieldCollapse
            {
                Field = Field<Project>(p => p.State),
                MaxConcurrentGroupSearches = 1000,
                InnerHits = new InnerHits
                {
                    Name = nameof(StateOfBeing).ToLowerInvariant(),
                    Size = 5,
                    From = 1
                }
            }
        };

        protected override string UrlPath => $"/{DefaultSeeder.ProjectsAliasFilter}/_search";

        protected override void ExpectResponse(ISearchResponse<Project> response)
        {
            var numberOfStates = Enum.GetValues(typeof(StateOfBeing)).Length;
            response.HitsMetadata.Total.Value.Should().BeGreaterThan(numberOfStates);
            response.Hits.Count.Should().Be(numberOfStates);
            foreach (var hit in response.Hits)
            {
                var name = nameof(StateOfBeing).ToLowerInvariant();
                hit.InnerHits.Should().NotBeNull().And.ContainKey(name);
                var innerHits = hit.InnerHits[name];
                innerHits.Hits.Total.Should().NotBeNull();
                innerHits.Hits.Total.Value.Should().BeGreaterThan(0);
            }
        }
    }

    public class FieldCollapseMultipleInnerHitsUsageTests : SearchUsageTestBase
    {
        private const string First = "first";
        private const string Second = "second";

        public FieldCollapseMultipleInnerHitsUsageTests(ReadOnlyCluster cluster, EndpointUsage usage) : base(cluster, usage) { }

        protected override object ExpectJson => new
        {
            collapse = new
            {
                field = "state",
                inner_hits = new[]
                {
                    new { name = First, size = 1 },
                    new { name = Second, size = 2 }
                }
            }
        };

        protected override Func<SearchDescriptor<Project>, ISearchRequest> Fluent => s => s
            .Index(DefaultSeeder.ProjectsAliasFilter)
            .Collapse(c => c
                .Field(p => p.State)
                .InnerHitsMany(i => i.Name(First).Size(1), i => i.Name(Second).Size(2)));

        protected override SearchRequest<Project> Initializer => new SearchRequest<Project>(DefaultSeeder.ProjectsAliasFilter)
        {
            Collapse = new FieldCollapse
            {
                Field = Field<Project>(p => p.State),
                InnerHitsDefinitions = new IInnerHits[]
                {
                    new InnerHits { Name = First, Size = 1 },
                    new InnerHits { Name = Second, Size = 2 }
                }
            }
        };

        protected override string UrlPath => $"/{DefaultSeeder.ProjectsAliasFilter}/_search";

        protected override void ExpectResponse(ISearchResponse<Project> response)
        {
            response.Hits.Count.Should().Be(Enum.GetValues(typeof(StateOfBeing)).Length);
            foreach (var hit in response.Hits)
            {
                hit.InnerHits.Should().ContainKeys(First, Second);
                hit.InnerHits[First].Hits.Hits.Should().HaveCount(1);
                hit.InnerHits[Second].Hits.Hits.Should().HaveCount(2);
            }
        }
    }

    public class FieldCollapseSecondLevelUsageTests : SearchUsageTestBase
    {
        public FieldCollapseSecondLevelUsageTests(ReadOnlyCluster cluster, EndpointUsage usage) : base(cluster, usage) { }

        protected override object ExpectJson => new
        {
            _source = new { excludes = new[] { "*" } },
            collapse = new
            {
                field = "state",
                inner_hits = new
                {
                    _source = new
                    {
                        excludes = new[] { "*" }
                    },
                    collapse = new
                    {
                        field = "name"
                    },
                    from = 1,
                    name = "stateofbeing",
                    size = 5
                },
                max_concurrent_group_searches = 1000
            }
        };

        protected override Func<SearchDescriptor<Project>, ISearchRequest> Fluent => s => s
            .Source(source => source.ExcludeAll())
            .Index(DefaultSeeder.ProjectsAliasFilter)
            .Collapse(c => c
                .Field(f => f.State)
                .MaxConcurrentGroupSearches(1000)
                .InnerHits(i => i
                    .Source(source => source.ExcludeAll())
                    .Name(nameof(StateOfBeing).ToLowerInvariant())
                    .Size(5)
                    .From(1)
                    .Collapse(c2 => c2
                        .Field(p => p.Name)
                    )
                )
            );

        protected override SearchRequest<Project> Initializer => new SearchRequest<Project>(DefaultSeeder.ProjectsAliasFilter)
        {
            Source = SourceFilter.ExcludeAll,
            Collapse = new FieldCollapse
            {
                Field = Field<Project>(p => p.State),
                MaxConcurrentGroupSearches = 1000,
                InnerHits = new InnerHits
                {
                    Source = SourceFilter.ExcludeAll,
                    Name = nameof(StateOfBeing).ToLowerInvariant(),
                    Size = 5,
                    From = 1,
                    Collapse = new FieldCollapse
                    {
                        Field = Field<Project>(p => p.Name)
                    }
                }
            }
        };

        protected override string UrlPath => $"/{DefaultSeeder.ProjectsAliasFilter}/_search";

        protected override void ExpectResponse(ISearchResponse<Project> response)
        {
            var numberOfStates = Enum.GetValues(typeof(StateOfBeing)).Length;
            response.HitsMetadata.Total.Value.Should().BeGreaterThan(numberOfStates);
            response.Hits.Count.Should().Be(numberOfStates);
            foreach (var hit in response.Hits)
            {
                var name = nameof(StateOfBeing).ToLowerInvariant();
                hit.InnerHits.Should().NotBeNull().And.ContainKey(name);
                var innerHits = hit.InnerHits[name];
                innerHits.Hits.Total.Should().NotBeNull();
                innerHits.Hits.Total.Value.Should().BeGreaterThan(0);

                var i = 0;
                foreach (var innerHit in innerHits.Hits.Hits)
                {
                    i++;
                    innerHit.Fields.Should()
                        .NotBeEmpty()
                        .And.ContainKey("name");
                }

                i.Should().NotBe(0, "we expect to inspect 2nd level collapsed fields");
            }
        }
    }
}
