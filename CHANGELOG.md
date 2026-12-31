# CHANGELOG
Inspired from [Keep a Changelog](https://keepachangelog.com/en/1.0.0/)

## [Unreleased]
### ⚠️ Breaking Changes ⚠️
### Changed
- Stream response bodies directly into both System.Text.Json serializers. Both now accept a leading UTF-8 byte order mark (BOM) before a JSON value. ([#1148](https://github.com/opensearch-project/opensearch-net/pull/1148))
- Migrated the repository solution from `OpenSearch.sln` to `OpenSearch.slnx` ([#1137](https://github.com/opensearch-project/opensearch-net/pull/1137))
- Reduced typed search response allocations by deserializing document sources directly with the built-in System.Text.Json serializer. With System.Text.Json 10 or later, lazy documents, fields, and aggregations also avoid intermediate JSON strings. ([#1152](https://github.com/opensearch-project/opensearch-net/pull/1152))
- Replaced the `Dependabot PR actions` workflow, which failed on every Dependabot PR, with `.github/changelog-dependencies.py`, which adds the `### Dependencies` entries from git history when a release is prepared ([#1153](https://github.com/opensearch-project/opensearch-net/pull/1153))
### Added
- Added support for multiple inner hits in field collapse. ([#1143](https://github.com/opensearch-project/opensearch-net/pull/1143))
- Added support for the Learning to Rank plugin's `sltr` query. ([#1146](https://github.com/opensearch-project/opensearch-net/pull/1146))
- Added `ZeroTermsQuery` to `MatchPhraseQuery`. ([#1155](https://github.com/opensearch-project/opensearch-net/pull/1155))
### Removed
### Fixed
- Re-enabled three OpenSearch YAML integration tests after validating them against released clusters ([#1144](https://github.com/opensearch-project/opensearch-net/pull/1144))
- Temporarily skipped four unreleased OpenSearch YAML integration tests for `indices.describe_settings` until the API is available in the generated client ([#1138](https://github.com/opensearch-project/opensearch-net/pull/1138))
### Dependencies
- Bumps `YamlDotNet` from 16.3.0 to 18.1.1 to address CVE-2026-142212 ([#1136](https://github.com/opensearch-project/opensearch-net/pull/1136))
- Bumps `FSharp.Data` from 8.2.0 to 8.2.1 ([#1132](https://github.com/opensearch-project/opensearch-net/pull/1132))
- Bumps `CSharpier.Core` from 1.4.1 to 1.4.2 ([#1131](https://github.com/opensearch-project/opensearch-net/pull/1131))
- Bumps `AWSSDK.Core` from 4.1.1.2 to 4.1.1.3 ([#1130](https://github.com/opensearch-project/opensearch-net/pull/1130))
- Bumps `YamlDotNet` from 18.1.1 to 18.1.2 ([#1147](https://github.com/opensearch-project/opensearch-net/pull/1147))
- Bumps `Markdig` from 1.6.0 to 1.7.0 ([#1151](https://github.com/opensearch-project/opensearch-net/pull/1151))
- Bumps `Microsoft.Extensions.Caching.Memory` from 11.0.0 to 11.0.1 ([#1141](https://github.com/opensearch-project/opensearch-net/pull/1141))

## [2.4.0]
### ⚠️ Breaking Changes ⚠️
### Changed
- Moved NuGet package versions to a central `Directory.Packages.props` using Central Package Management, so each project no longer pins its own package versions ([#1091](https://github.com/opensearch-project/opensearch-net/pull/1091))
### Added
- Added a `.NET format` GitHub Actions workflow that runs `dotnet format --verify-no-changes` on pushes and pull requests to `main`
- Added `HttpConnection.CreateDefaultSocketsHttpHandler(settings)` to build a `SocketsHttpHandler` from connection settings, for use as the primary handler of an `HttpClient` passed to `HttpConnection(Func<RequestData, HttpClient>)` ([#1087](https://github.com/opensearch-project/opensearch-net/pull/1087))
- Added `HttpConnection.CreateDefaultHttpMessageHandler(settings)` to build the default `HttpMessageHandler` for connection settings, returning `SocketsHttpHandler` on .NET Core 2.1+ and `HttpClientHandler` otherwise. The default `HttpConnection` still uses `HttpClientHandler` ([#1087](https://github.com/opensearch-project/opensearch-net/pull/1087))
- Added the `security.create_action_groups` and `security.create_role_mappings` low-level APIs (`CreateActionGroups`, `CreateRoleMappings`), from the latest OpenSearch API specification ([#1090](https://github.com/opensearch-project/opensearch-net/pull/1090))
### Removed
### Fixed
- Fixed the code generator emitting duplicate low-level client overloads by merging paths that share a signature into one method with optional path parts ([#1121](https://github.com/opensearch-project/opensearch-net/pull/1121))
- Fixed the code generator emitting an undefined `Ishards` type for properties that reference a schema through a `$ref` alias ([#1122](https://github.com/opensearch-project/opensearch-net/pull/1122))
- Fixed `OpenSearch.Net.Auth.AwsSigV4` throwing `MissingMethodException` on AWSSDK.Core 4.1.x by calling `AWSSDKUtils.CompressSpaces(string, bool)` explicitly ([#1110](https://github.com/opensearch-project/opensearch-net/pull/1110))
- Fixed CI discovering no tests in the custom xunit test projects by pinning `xunit.runner.visualstudio` back to 2.8.2 for them ([#1123](https://github.com/opensearch-project/opensearch-net/pull/1123))
### Dependencies
- Bumps `FSharp.Core` from 10.1.401 to 11.0.101 ([#1094](https://github.com/opensearch-project/opensearch-net/pull/1094), [#1107](https://github.com/opensearch-project/opensearch-net/pull/1107))
- Bumps `JetBrains.Annotations` from 2024.3.0 to 2026.2.0 ([#1086](https://github.com/opensearch-project/opensearch-net/pull/1086))
- Bumps `Markdig` from 0.41.3 to 1.6.0 ([#1098](https://github.com/opensearch-project/opensearch-net/pull/1098))
- Bumps `JunitXml.TestLogger` from 6.1.0 to 8.1.0 ([#1097](https://github.com/opensearch-project/opensearch-net/pull/1097))
- Bumps `Microsoft.Extensions.Caching.Memory` from 8.0.1 to 11.0.0 ([#1114](https://github.com/opensearch-project/opensearch-net/pull/1114))
- Bumps `Microsoft.NET.Test.Sdk` from 17.14.1 to 18.12.0 ([#1118](https://github.com/opensearch-project/opensearch-net/pull/1118))
- Bumps `CSharpier.Core` from 1.3.0 to 1.4.1 ([#1117](https://github.com/opensearch-project/opensearch-net/pull/1117))
- Bumps `AWSSDK.Core` from 4.0.102 to 4.1.1.2, except on `net8.0` where `OpenSearch.Net.Auth.AwsSigV4` stays on 4.0.102.18 ([#1096](https://github.com/opensearch-project/opensearch-net/pull/1096), [#1120](https://github.com/opensearch-project/opensearch-net/pull/1120))

## [2.3.0]
### ⚠️ Breaking Changes ⚠️
### Changed
### Added
- Added fluent processor builders to the search pipeline `Put` API ([#1063](https://github.com/opensearch-project/opensearch-net/pull/1063))
- Added fluent `Query(q => ...)` overloads to generated types with query properties ([#1063](https://github.com/opensearch-project/opensearch-net/pull/1063))
- Added `DocumentId` to `BulkAll` to set each document's `_id` from a function of the document ([#1065](https://github.com/opensearch-project/opensearch-net/pull/1065))
- Added the `cluster.describe_settings` low-level API (`DescribeSettings`) and the `updated_time` property to the ML `Message` type, from the latest OpenSearch API specification ([#1059](https://github.com/opensearch-project/opensearch-net/pull/1059), [#1078](https://github.com/opensearch-project/opensearch-net/pull/1078))
- Added `HttpConnection(HttpClient)`, `HttpConnection(Func<RequestData, HttpClient>)` and `HttpConnection(Func<RequestData, HttpMessageHandler>)` constructors to send requests through a caller-owned `HttpClient` or handler (e.g. an `IHttpClientFactory` client's handler pipeline), and `HttpConnection.CreateDefaultHttpClientHandler(settings)` to build a handler from connection settings ([#1027](https://github.com/opensearch-project/opensearch-net/issues/1027))
### Removed
### Fixed
- Fixed search pipeline processor descriptors serializing as `null` ([#1063](https://github.com/opensearch-project/opensearch-net/pull/1063))
- Fixed flaky YAML tests caused by the query-insights plugin creating `top_queries-*` indexes mid-run, by setting the top N queries exporter to `none` in CI ([#1034](https://github.com/opensearch-project/opensearch-net/issues/1034))
- Fixed `RateLimiter.Limit` and `DeleteAgenticMemoryQueryResponse.Failures` failing to deserialize, by typing them as `double?` and `IList<BulkIndexByScrollFailure>` to match what the server returns ([#1072](https://github.com/opensearch-project/opensearch-net/pull/1072))
- Fixed JSON serializers and converters parsing numeric wire values with the current thread culture instead of `InvariantCulture`, which could misparse under a non-invariant culture ([#1076](https://github.com/opensearch-project/opensearch-net/issues/1076))
### Dependencies
- Bumps `FSharp.Core` from 9.0.300 to 10.1.401 ([#1061](https://github.com/opensearch-project/opensearch-net/pull/1061))
- Bumps `FSharp.Data` from 6.6.0 to 8.2.0 ([#1062](https://github.com/opensearch-project/opensearch-net/pull/1062))
- Bumps `Fake.Core.Environment`, `Fake.Core.SemVer`, `Fake.IO.FileSystem`, and `Fake.Tools.Git` from 6.1.4 to 6.2.0 ([#1071](https://github.com/opensearch-project/opensearch-net/pull/1071))
- Bumps `Fake.IO.Zip` from 6.1.4 to 6.2.0 ([#1075](https://github.com/opensearch-project/opensearch-net/pull/1075))

## [2.2.0]
### ⚠️ Breaking Changes ⚠️
### Changed

- Updated API spec downloader to fetch from `https://api-spec.opensearch.org/opensearch-openapi.yaml` instead of the branch-pinned GitHub releases URL; removed the `--branch` CLI parameter from the ApiGenerator ([#1030](https://github.com/opensearch-project/opensearch-net/pull/1030))

### Added
- Added a pull request template ([#1056](https://github.com/opensearch-project/opensearch-net/pull/1056))

- Added initial support for the bulk streaming API ([#935](https://github.com/opensearch-project/opensearch-net/pull/935))
- Added `DiscoveredMaster` and `DiscoveredClusterManager` properties to `ClusterHealthResponse` ([#1044](https://github.com/opensearch-project/opensearch-net/issues/1044))
- Added `Uuid`, `Version`, `VersionId`, `RemoteStoreIndexShallowCopy`, and `DataStreams` properties to the typed `Snapshot` response type, and a `Region` property to `IS3RepositorySettings` ([#1045](https://github.com/opensearch-project/opensearch-net/issues/1045))
- Extended the `BulkAll` helper with exponential-backoff-with-jitter retries (`RetryBaseDelay`/`RetryMaxDelay`), document-ID affinity routing (`DocumentAffinityKey`) that preserves per-key ordering, a fluent `WaitForActiveShards`, and a `TotalDocumentsProcessed` progress counter ([#1020](https://github.com/opensearch-project/opensearch-net/pull/1020))
- Generate a high-level `search_relevance` namespace client (Search Relevance Workbench: query sets, judgments, search configurations, experiments, and stats) ([#1046](https://github.com/opensearch-project/opensearch-net/issues/1046))
- Brought the high-level `NeuralQuery` up to the documented field set, adding `max_distance`, `min_score`, `query_image`, `filter`, `query_tokens`, `semantic_field_search_analyzer`, `method_parameters`, `rescore`, and `expand_nested_docs` ([#1050](https://github.com/opensearch-project/opensearch-net/pull/1050))

### Removed
### Fixed
- Fixed the docs deployment failing at the `Deploy` step (`git failed with exit code 1`) by publishing via the native GitHub Actions Pages pipeline (`actions/upload-pages-artifact` + `actions/deploy-pages`) instead of force-pushing the `gh-pages` branch ([#1054](https://github.com/opensearch-project/opensearch-net/pull/1054))
- Fixed the high-level `KnnQuery` and `NeuralQuery` being silently dropped from a request when bounded by `max_distance` or `min_score` (radial search) instead of `k`; the conditionless check no longer requires `k` ([#1050](https://github.com/opensearch-project/opensearch-net/pull/1050))
- Fixed `SerializeAsync` and `DeserializeAsync` diagnostic spans measuring only Task creation time instead of actual execution time ([#950](https://github.com/opensearch-project/opensearch-net/issues/950))
- Replaced the GitHub App token with the `opensearch-ci-bot` PAT in the Code Generation workflow ([#1035](https://github.com/opensearch-project/opensearch-net/pull/1035))
- Fixed the Code Generation workflow failing to open its regeneration pull request with `remote: Duplicate header: "Authorization"` (git exit 128), by bumping `peter-evans/create-pull-request` to v7 ([#1042](https://github.com/opensearch-project/opensearch-net/pull/1042))
- Fixed the regenerated client failing to compile after the spec began modeling the `cat`/`list` `format` parameter as an enum (`CatResponseFormat`/`ListResponseFormat`), by adding a `SetAcceptHeader(Enum)` overload to the low-level `RequestParameters` and high-level `RequestBase` ([#1043](https://github.com/opensearch-project/opensearch-net/pull/1043))

### Dependencies
- Bumps `AWSSDK.Core` from 4.0.100.4 to 4.0.102 ([#1031](https://github.com/opensearch-project/opensearch-net/pull/1031))
- Bumps `CSharpier.Core` from 1.0.3 to 1.3.0 ([#1024](https://github.com/opensearch-project/opensearch-net/pull/1024))
- Bumps `FluentAssertions` from 8.5.0 to 8.11.0 ([#1053](https://github.com/opensearch-project/opensearch-net/pull/1053))
- Bumps `Bullseye` from 6.1.0 to 6.2.0 ([#1039](https://github.com/opensearch-project/opensearch-net/pull/1039))
- Bumps `Fake.IO.Zip` from 6.1.3 to 6.1.4 ([#1040](https://github.com/opensearch-project/opensearch-net/pull/1040))
- Bumps `Fake.Core.Environment`, `Fake.Core.SemVer`, `Fake.IO.FileSystem`, and `Fake.Tools.Git` from 6.1.3 to 6.1.4 ([#1033](https://github.com/opensearch-project/opensearch-net/pull/1033))

## [2.1.0]
### ⚠️ Breaking Changes ⚠️
### Changed
- Added OpenSearch 3.8.0 to the CI integration test matrix ([#1014](https://github.com/opensearch-project/opensearch-net/pull/1014))
### Added
- Added a `System.Text.Json` opt-in for the low-level client (`ConnectionConfiguration.UseSystemTextJson()`, plus the `OSC_USE_STJ` environment variable), mirroring the existing high-level `ConnectionSettings.UseSystemTextJson()` switch, so a standalone low-level client can select the same engine independently of a high-level one ([#388](https://github.com/opensearch-project/opensearch-net/issues/388))
- Added native OpenTelemetry tracing via `System.Diagnostics.ActivitySource`, emitting a client span per request with standard semantic convention tags (`db.system`, `db.operation`, `server.address`, `server.port`, `http.request.method`, `http.response.status_code`, `url.full`); subscribe with `AddSource("OpenSearch.Net.RequestPipeline")` ([#1010](https://github.com/opensearch-project/opensearch-net/issues/1010))
- Generate high-level `ml` and `search_pipeline` namespace clients (typed requests, responses, descriptors, shared models, and wrapper-key discriminated unions) from the OpenAPI spec via plugin-based model code generation (`--include-high-level`). Includes `GlobalMappedTypes` for rich C# types (Id, IndexName, Indices, IIndexSettings), `PropertyTypeOverrides` for wrapper types (IProperties, IAliases), and an AOS sample with SigV4 signing ([#1017](https://github.com/opensearch-project/opensearch-net/pull/1017))
- Added support for `wildcard` field type ([#1004](https://github.com/opensearch-project/opensearch-net/pull/1004))
- Added support for `data_type` (byte vectors), `space_type`, `mode`, and `compression_level` on the `knn_vector` field mapping ([#994](https://github.com/opensearch-project/opensearch-net/issues/994))
- Added support for `method_parameters`, `rescore`, and `expand_nested_docs` on `KnnQuery` ([#994](https://github.com/opensearch-project/opensearch-net/issues/994))
### Removed
- Removed support for the `net6.0` target as .NET 6 is EOL ([#1008](https://github.com/opensearch-project/opensearch-net/pull/1008))
### Fixed
- Fixed `OpenSearch.Net.Auth.AwsSigV4` targeting only `netstandard2.0`, which forced `net8.0`/`net10.0` consumers onto the netstandard build and dragged in BCL shim packages (e.g. `Microsoft.Bcl.AsyncInterfaces`) that conflict with the framework's built-in assemblies and could crash the test host. The package now multi-targets `netstandard2.0;netstandard2.1;net8.0;net10.0` to match `OpenSearch.Net`, so modern consumers get a shim-free build ([#949](https://github.com/opensearch-project/opensearch-net/issues/949))
- Fixed flaky `MultiGetParentApiTests` integration test on 3.x by disabling k-NN derived source on the `project` test index, avoiding a server-side `AlreadyClosedException` race between segment merges and `_mget` ([#988](https://github.com/opensearch-project/opensearch-net/issues/988))
- Fixed `DynamicResponse` and `ServerError` parsing (`ResponseBuilder`, `ServerError.Create`/`TryCreate`/`CreateAsync`) ignoring the configured serializer and always deserializing through the legacy Utf8Json engine, even when the low- or high-level client had opted into `System.Text.Json` ([#388](https://github.com/opensearch-project/opensearch-net/issues/388))
- Fixed the low-level `System.Text.Json` engine silently dropping `ServerError.Status`/`Error` (and any other `[DataMember]` property exposed through a non-public setter) by registering the existing `InterfaceDataContractResolver`, matching the high-level engine's `HighLevelContractResolver` ([#388](https://github.com/opensearch-project/opensearch-net/issues/388))
- Fixed `MaxTimeoutReached`, `MaxRetriesReached`, and `FailedOverAllNodes` audit events having `Ended` stuck at `default(DateTime)` due to undisposed `Auditable` instances in `RequestPipeline.CreateClientException` ([#998](https://github.com/opensearch-project/opensearch-net/issues/998))
- Fixed flaky `MovingAverageHoltWintersUsageTests` integration test which asserted moving-average values are non-negative; Holt-Winters forecasts can legitimately be negative, so the assertion now only checks the values deserialize to finite numbers ([#1000](https://github.com/opensearch-project/opensearch-net/issues/1000))
- Fixed `DeleteByQueryResponse.IsValid` and `UpdateByQueryResponse.IsValid` returning `true` on transport-level failures (no HTTP response) by restoring the `ApiCall.Success` check that the overrides had dropped ([#997](https://github.com/opensearch-project/opensearch-net/issues/997))
### Dependencies
- Bumps `Microsoft.SourceLink.GitHub` from 8.0.0 to 10.0.111 to resolve CVE-2026-62900 in the transitive `Microsoft.Build.Tasks.Git` dependency ([#1021](https://github.com/opensearch-project/opensearch-net/issues/1021))
- Bumps `AWSSDK.Core` from 4.0.7.1 to 4.0.100.4 ([#993](https://github.com/opensearch-project/opensearch-net/pull/993))
- Bumps `Bogus` from 35.6.3 to 35.6.5 ([#972](https://github.com/opensearch-project/opensearch-net/pull/972))
- Bumps `Bullseye` from 5.0.0 to 6.1.0 ([#973](https://github.com/opensearch-project/opensearch-net/pull/973))

## [2.0.0]

### ⚠️ Breaking Changes ⚠️
- As part of [efforts to re-generate the client](https://github.com/opensearch-project/opensearch-net/pulls?q=is%3Apr+label%3Acode-gen+is%3Aclosed) from our [OpenAPI specification](https://github.com/opensearch-project/opensearch-api-specification) there have been numerous corrections and changes that resulted in breaking changes. Please refer to [UPGRADING.md](UPGRADING.md) for a complete list of these breakages and any relevant guidance for upgrading to this version of the client.

### Changed
- Changed the namespace client properties on `IOpenSearchClient` to return corresponding interfaces to better enable mocking & unit testing ([#646](https://github.com/opensearch-project/opensearch-net/pull/646))
- Changed `NeuralQuery`'s `ModelId` to be optional ([#917](https://github.com/opensearch-project/opensearch-net/pull/917))
- Hardened `AwsSigV4HttpConnection` by computing the SigV4 signature against public crypto primitives (`System.Security.Cryptography`) and the public `AWSSDKUtils` helpers instead of the version-unstable internal `Amazon.Runtime.Internal.Auth.AWS4Signer` API. Produced signatures are unchanged — verified byte-for-byte against the existing known-answer tests and AWS's published SigV4 reference vector (for all `DateTimeKind`s, since the previous internal signer also normalized the signing time to UTC). ([#987](https://github.com/opensearch-project/opensearch-net/pull/987))
- Changed unreleased integration test matrix to use specific branch versions `1.3` and `2.19` ([#984](https://github.com/opensearch-project/opensearch-net/pull/984))
- Changed overrided docker image to major version instead of specific minor version in Jenkinsfile ([#991](https://github.com/opensearch-project/opensearch-net/pull/991))

### Added
- Added an opt-in `System.Text.Json`-based high-level serializer engine. The default remains the bundled Utf8Json engine; opt in with `new ConnectionSettings(...).UseSystemTextJson()` or the `OSC_USE_STJ=true` environment variable. See [UPGRADING.md](UPGRADING.md) for details.
- Added conditions to the Microsoft.CSharp, System.Buffers & System.Diagnostics.DiagnosticSource dependencies so that they are not included on net 6+ as the newer framework's natively provides those dependencies. ([#930](https://github.com/opensearch-project/opensearch-net/pull/930))
- Added support for Hybrid query ([#917](https://github.com/opensearch-project/opensearch-net/pull/917))
- Added support for `combined_fields` query ([#956](https://github.com/opensearch-project/opensearch-net/issues/956))
- Added support for `MaxDistance` and `MinScore` to `KnnQuery` ([#917](https://github.com/opensearch-project/opensearch-net/pull/917))
- Added support for overriding the SigV4 signing host via the `Host` header, allowing requests to be dispatched to a different host/port than they are signed for (e.g. SSH local port forwarding or connecting directly to a tunnel), see [#978](https://github.com/opensearch-project/opensearch-net/issues/978)
- Added 3.x support ([#974](https://github.com/opensearch-project/opensearch-net/pull/974))

### Removed
- Removed support for the `net461` target ([#256](https://github.com/opensearch-project/opensearch-net/pull/256))
- Removed the `Features` API which is not supported by OpenSearch from the low-level client ([#331](https://github.com/opensearch-project/opensearch-net/pull/331))
- Removed the deprecated low-level `IndexTemplateV2` APIs in favour of the `ComposableIndexTemplate` APIs ([#437](https://github.com/opensearch-project/opensearch-net/pull/437))
- Removed support for dotnet 5 and dotnet 6 as they are EOL and out of support

### Fixed
- Fixed naming of `ClusterManagerTimeout` and `MasterTimeout` properties from `*TimeSpanout` in the low-level client ([#332](https://github.com/opensearch-project/opensearch-net/pull/332))
- Fixed `StackOverflowException` when serializing a `KnnVectorProperty` returned from a custom `IPropertyVisitor` via `AutoMap` ([#963](https://github.com/opensearch-project/opensearch-net/pull/963))
- Stabilized flaky pipeline-aggregation integration tests (moving average/function, derivative, serial differencing) that depended on the seeded date distribution filling every `date_histogram` bucket

### Dependencies
- Bumps `System.Diagnostics.DiagnosticSource` from 6.0.1 to 8.0.1
- Bumps `YamlDotNet` from 16.0.0 to 16.3.0
- Bumps `AWSSDK.Core` from 3.7.400.11 to 4.0.7.4
- Bumps `Fake.Core.SemVer` from 6.1.0 to 6.1.3
- Bumps `Bogus` from 35.6.0 to 35.6.3
- Bumps `Fake.Core.Environment` from 6.1.0 to 6.1.3
- Bumps `FluentAssertions` from 6.12.0 to 8.5.0
- Bumps `Microsoft.NET.Test.Sdk` from 17.11.0 to 17.13.0
- Bumps `Microsoft.TestPlatform.ObjectModel` from 17.11.0 to 17.14.1
- Bumps `BenchMarkDotNet` from 0.13.12 to 0.15.0
- Bumps `Fake.IO.FileSystem` from 6.1.0 to 6.1.3
- Bumps `Fake.IO.Zip` from 6.1.0 to 6.1.3
- Bumps `Fake.Tools.Git` from 6.1.0 to 6.1.3
- Bumps `CSharpier.Core` from 0.29.1 to 1.0.3
- Bumps `Proc` from 0.8.1 to 0.9.1
- Bumps `System.Text.Json` from 8.0.4 to 8.0.6
- Bumps `JunitXml.TestLogger` from 4.0.254 to 6.1.0
- Bumps `FSharp.Core` from 8.0.400 to 9.0.300
- Bumps `JetBrains.Annotations` from 2024.2.0 to 2024.3.0
- Bumps `Microsoft.Extensions.Caching.Memory` from 6.0.0 to 8.0.1
- Bumps `xunit` from 2.8.0 to 2.9.3
- Bumps `System.Buffers` from 4.5.1 to 4.6.1
- Bumps `NSwag.Core` from 14.1.0 to 14.4.0
- Bumps `Argu` from 6.2.4 to 6.2.5
- Bumps `SemanticVersioning` from 2.0.2 to 3.0.0
- Bumps `FSharp.Data` from 6.4.0 to 6.6.0
- Bumps `Octokit` from 13.0.1 to 14.0.0
- Bumps `Spectre.Console` from 0.49.1 to 0.50.0
- Bumps `System.CommandLine.DragonFruit` from 0.3.0-alpha.20371.2 to 0.3.0-alpha.21216.1
- Bumps `DiffPlex` from 1.7.2 to 1.8.0
- Bumps `SharpYaml` from 2.1.1 to 2.1.3
- Bumps `System.CommandLine` from 2.0.0-beta4.22272.1 to 2.0.0-beta6.25358.103
- Bumps `Markdig` from 0.41.2 to 0.41.3

## [1.8.0]
### Added
- Added support for the `neural` query type and `text_embedding` ingest processor type ([#636](https://github.com/opensearch-project/opensearch-net/pull/636))
- Added support for the `Cat.PitSegments` and `Cat.SegmentReplication` APIs ([#527](https://github.com/opensearch-project/opensearch-net/pull/527))
- Added support for `MinScore` on `ScriptScoreQuery` ([#624](https://github.com/opensearch-project/opensearch-net/pull/624))
- Added support for serializing the `DateOnly` and `TimeOnly` types ([#734](https://github.com/opensearch-project/opensearch-net/pull/734))
- Added support for the `Ext` parameter on `SearchRequest` ([#738](https://github.com/opensearch-project/opensearch-net/pull/738))
- Added support for the `Indices.Stats` API ([#753](https://github.com/opensearch-project/opensearch-net/pull/753))

### Dependencies
- Bumps `AWSSDK.Core` from 3.7.204.12 to 3.7.400.11
- Bumps `Bogus` from 35.3.0 to 35.6.0
- Bumps `xunit` from 2.7.1 to 2.8.0
- Bumps `FSharp.Core` from 8.0.100 to 8.0.400
- Bumps `xunit.runner.visualstudio` from 2.5.8 to 2.8.2
- Bumps `CSharpier.Core` from 0.27.3 to 0.29.1
- Bumps `Spectre.Console` from 0.48.0 to 0.49.1
- Bumps `Nullean.VsTest.Pretty.TestLogger` from 0.3.0 to 0.4.0
- Bumps `Microsoft.NET.Test.Sdk` from 17.9.0 to 17.11.0
- Bumps `Microsoft.TestPlatform.ObjectModel` from 17.9.0 to 17.11.0
- Bumps `Octokit` from 11.0.0 to 13.0.1
- Bumps `System.Reactive` from 6.0.0 to 6.0.1
- Bumps `Argu` from 6.2.3 to 6.2.4
- Bumps `YamlDotNet` from 15.1.2 to 16.0.0
- Bumps `NSwag.Core` from 14.0.7 to 14.1.0
- Bumps `System.Text.Json` from 8.0.3 to 8.0.4
- Bumps `JetBrains.Annotations` from 2023.3.0 to 2024.2.0
- Bumps `JunitXml.TestLogger` from 3.1.12 to 4.0.254
- Bumps `Fake.Core.SemVer` from 6.0.0 to 6.1.0
- Bumps `Fake.Core.Environment` from 6.0.0 to 6.1.0
- Bumps `Fake.IO.FileSystem` from 6.0.0 to 6.1.0
- Bumps `Fake.IO.Zip` from 5.23.1 to 6.1.0
- Bumps `Fake.Tools.Git` from 5.23.1 to 6.1.0

## [1.7.1]
### Fixed
- Fixed the deserialization of S3 snapshot repositories without settings ([#587](https://github.com/opensearch-project/opensearch-net/pull/587))

### Dependencies
- Bumps `System.Diagnostics.DiagnosticSource` from 6.0.1 to 8.0.0
- Bumps `System.Text.Json` from 8.0.1 to 8.0.3
- Bumps `Argu` from 6.2.1 to 6.2.3
- Bumps `FSharp.Data` from 6.3.0 to 6.4.0
- Bumps `NSwag.Core.Yaml` from 14.0.3 to 14.0.7
- Bumps `DiffPlex` from 1.7.1 to 1.7.2
- Bumps `JunitXml.TestLogger` from 3.0.134 to 3.1.12
- Bumps `Octokit` from 10.0.0 to 11.0.0
- Bumps `xunit` from 2.7.0 to 2.7.1
- Bumps `xunit.runner.visualstudio` from 2.5.7 to 2.5.8

## [1.7.0]
### Added
- Added `.Strict(...)`, `.Verbatim(...)`, `.Name(...)` methods on `QueryContainer` to help modify contained query attributes  ([#509](https://github.com/opensearch-project/opensearch-net/pull/509))

### Fixed
- Fixed `HttpConnection.ConvertHttpMethod` to support `Patch` method ([#489](https://github.com/opensearch-project/opensearch-net/pull/489))
- Fixed `IEnumerable<int?>` property mapping. ([#503](https://github.com/opensearch-project/opensearch-net/pull/503))
- Fixed `ConnectionConfiguration.DefaultMemoryStreamFactory` actually used as default. ([#552](https://github.com/opensearch-project/opensearch-net/pull/552))
- Fixed passing `"auto"` to the `slices` parameter ([#553](https://github.com/opensearch-project/opensearch-net/pull/553))

### Dependencies
- Bumps `NSwag.Core.Yaml` from 13.19.0 to 14.0.3
- Bumps `CSharpier.Core` from 0.25.0 to 0.27.3
- Bumps `System.Text.Encodings.Web` from 7.0.0 to 8.0.0
- Bumps `xunit.runner.visualstudio` from 2.5.4 to 2.5.7
- Bumps `xunit` from 2.6.2 to 2.7.0
- Bumps `Argu` from 6.1.1 to 6.2.1
- Bumps `Microsoft.NET.Test.Sdk` from 17.7.2 to 17.9.0
- Bumps `JetBrains.Annotations` from 2023.2.0 to 2023.3.0
- Bumps `Bogus` from 34.0.2 to 35.3.0
- Bumps `Octokit` from 9.0.0 to 10.0.0
- Bumps `FSharp.Core` from 8.0.100 to 8.0.101
- Bumps `Proc` from 0.6.2 to 0.8.1
- Bumps `System.Text.Json` from 8.0.0 to 8.0.1
- Bumps `Bullseye` from 4.2.1 to 5.0.0
- Bumps `BenchMarkDotNet` from 0.13.11 to 0.13.12
- Bumps `Microsoft.TestPlatform.ObjectModel` from 17.8.0 to 17.9.0
- Bumps `SharpYaml` from 2.1.0 to 2.1.1

## [1.6.0]
### Added
- Added support for point-in-time search and associated APIs ([#405](https://github.com/opensearch-project/opensearch-net/pull/405))
- Added support for the component template APIs ([#411](https://github.com/opensearch-project/opensearch-net/pull/411))
- Added support for the composable index template APIs ([#437](https://github.com/opensearch-project/opensearch-net/pull/437))
- Added high-level DSL for raw HTTP methods ([#447](https://github.com/opensearch-project/opensearch-net/pull/447))

### Deprecated
- Deprecated the low-level `IndexTemplateV2` APIs in favour of the new `ComposableIndexTemplate` APIs ([#454](https://github.com/opensearch-project/opensearch-net/pull/454))

### Dependencies
- Bumps `FSharp.Data` from 6.2.0 to 6.3.0
- Bumps `BenchMarkDotNet` from 0.13.7 to 0.13.11
- Bumps `AWSSDK.Core` from 3.7.202.1 to 3.7.204.12
- Bumps `xunit.runner.visualstudio` from 2.5.0 to 2.5.4
- Bumps `Octokit` from 7.1.0 to 9.0.0
- Bumps `FSharp.Core` from 7.0.400 to 8.0.100
- Bumps `xunit` from 2.4.2 to 2.6.2
- Bumps `Microsoft.TestPlatform.ObjectModel` from 17.7.2 to 17.8.0
- Bumps `System.Text.Json` from 7.0.3 to 8.0.0
- Bumps `Microsoft.SourceLink.GitHub` from 1.1.1 to 8.0.0

## [1.5.0]
### Fixed
- Fix highlight max_analyzer_offset field name to match with the one introduced in OpenSearch 2.2.0 ([#322](https://github.com/opensearch-project/opensearch-net/pull/322))
- Fix null-ref exception when track total hits is disabled ([#341](https://github.com/opensearch-project/opensearch-net/pull/341))

### Dependencies
- Bumps `Microsoft.TestPlatform.ObjectModel` from 17.5.0 to 17.7.2
- Bumps `JunitXml.TestLogger` from 3.0.124 to 3.0.134
- Bumps `System.Reflection.Emit.Lightweight` from 4.3.0 to 4.7.0
- Bumps `BenchMarkDotNet` from 0.13.5 to 0.13.7
- Bumps `Microsoft.NET.Test.Sdk` from 17.6.2 to 17.7.2
- Bumps `AWSSDK.Core` from 3.7.106.29 to 3.7.202.1
- Bumps `Bullseye` from 3.3.0 to 4.2.1
- Bumps `xunit.runner.visualstudio` from 2.4.5 to 2.5.0
- Bumps `FluentAssertions` from 6.10.0 to 6.12.0
- Bumps `JetBrains.Annotations` from 2022.3.1 to 2023.2.0
- Bumps `Octokit` from 6.1.0 to 7.1.0
- Bumps `FSharp.Core` from 7.0.300 to 7.0.400

## [1.4.0]
### Added
- Added support for approximate k-NN search queries and k-NN vector index properties ([#215](https://github.com/opensearch-project/opensearch-net/pull/215))

### Dependencies
- Bumps `System.Reflection.Emit` from 4.3.0 to 4.7.0
- Bumps `Argu` from 5.5.0 to 6.1.1
- Bumps `Ben.Demystifier` from 0.1.4 to 0.4.1
- Bumps `System.Text.Json` from 7.0.1 to 7.0.3
- Bumps `Octokit` from 4.0.3 to 6.1.0
- Bumps `Fake.Core.Environment` from 5.23.1 to 6.0.0
- Bumps `Microsoft.TestPlatform.ObjectModel` from 17.4.1 to 17.5.0
- Bumps `SharpZipLib` from 1.4.1 to 1.4.2
- Bumps `AWSSDK.Core` from 3.7.103.17 to 3.7.106.29
- Bumps `Newtonsoft.Json` from 13.0.2 to 13.0.3
- Bumps `Microsoft.CSharp` from 4.6.0 to 4.7.0
- Bumps `FSharp.Data` from 5.0.2 to 6.2.0
- Bumps `BenchMarkDotNet` from 0.13.4 to 0.13.5
- Bumps `FSharp.Core` from 6.0.7 to 7.0.300
- Bumps `Microsoft.NET.Test.Sdk` from 17.4.1 to 17.6.2
- Bumps `Fake.IO.FileSystem` from 5.23.1 to 6.0.0
- Bumps `Microsoft.SourceLink.GitHub` from 1.0.0 to 1.1.1
- Bumps `System.Diagnostics.DiagnosticSource` from 6.0.0 to 6.0.1
- Bumps `System.Reactive` from 5.0.0 to 6.0.0
- Bumps `Proc` from 0.6.1 to 0.6.2

## [1.3.0]
### Added
- Added support for Amazon OpenSearch Serverless request signing ([#133](https://github.com/opensearch-project/opensearch-net/pull/133))

### Changed
- Updated SDK to .NET 6 ([#126](https://github.com/opensearch-project/opensearch-net/pull/126))

### Removed
- Removed `net461` target from internal packages ([#128](https://github.com/opensearch-project/opensearch-net/pull/128))

### Fixed
- Fixed parsing of date histogram buckets ([#131](https://github.com/opensearch-project/opensearch-net/pull/131))
- Allow passing both boolean and integer values to `TrackTotalHits` ([#121](https://github.com/opensearch-project/opensearch-net/pull/121))

### Security
- CVE-2019-0820: Removed transitive dependencies on `System.Text.RegularExpressions` from internal packages; **Client Not Impacted** ([#137](https://github.com/opensearch-project/opensearch-net/pull/137))

### Dependencies
- Bumps `SemanticVersioning` from 0.8.0 to 2.0.2
- Bumps `Microsoft.NET.Test.Sdk` from 16.5.0 to 17.4.1
- Bumps `Octokit` from 0.32.0 to 4.0.3
- Bumps `BenchMarkDotNet` from 0.13.1 to 0.13.4
- Bumps `System.Reactive` from 3.1.1 to 5.0.0
- Bumps `SharpZipLib` from 1.0.4 to 1.4.1 ([#136](https://github.com/opensearch-project/opensearch-net/pull/136))
- Bumps `FSharp.Core` from 4.7.0 to 6.0.7
- Bumps `FSharp.Data` from 3.1.1 to 5.0.2
- Bumps `AWSSDK.Core` from 3.7.12.11 to 3.7.103.17
- Bumps `JunitXml.TestLogger` from 2.1.78 to 3.0.124
- Bumps `Fake.*` from 5.15.0 to 5.23.1
- Bumps `ConfigureAwaitChecker.Analyzer` from 4.0.0 to 5.0.0.1
- Bumps `Bogus` from 22.1.2 to 34.0.2
- Bumps `ShellProgressBar` from 5.0.0 to 5.2.0
- Bumps `FluentAssertions` from 5.10.3 to 6.10.0
- Bumps `SharpYaml` from 1.6.5 to 2.1.0
- Bumps `Newtonsoft.Json` from 13.0.1 to 13.0.2
- Bumps `Fake.Core.SemVer` from 5.23.1 to 6.0.0
- Bumps `System.Diagnostics.DiagnosticSource` from 5.0.0 to 6.0.0
- Bumps `Microsoft.NETFramework.ReferenceAssemblies` from 1.0.0-preview.2 to 1.0.3

[Unreleased]: https://github.com/opensearch-project/opensearch-net/compare/v1.8.0...main
[1.8.0]: https://github.com/opensearch-project/opensearch-net/compare/v1.7.1...v1.8.0
[1.7.1]: https://github.com/opensearch-project/opensearch-net/compare/v1.7.0...v1.7.1
[1.7.0]: https://github.com/opensearch-project/opensearch-net/compare/v1.6.0...v1.7.0
[1.6.0]: https://github.com/opensearch-project/opensearch-net/compare/v1.5.0...v1.6.0
[1.5.0]: https://github.com/opensearch-project/opensearch-net/compare/v1.4.0...v1.5.0
[1.4.0]: https://github.com/opensearch-project/opensearch-net/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/opensearch-project/opensearch-net/compare/v1.2.0...v1.3.0
