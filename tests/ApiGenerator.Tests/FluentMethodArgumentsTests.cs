/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System.Collections.Generic;
using System.Linq;
using ApiGenerator.Domain.Code;
using ApiGenerator.Domain.Code.HighLevel.Methods;
using ApiGenerator.Domain.Specification;
using Xunit;

namespace ApiGenerator.Tests;

public class FluentMethodArgumentsTests
{
    [Fact]
    public void OptionalPart_WithPartlessRoute_IsChainedOnTheDescriptor()
    {
        var fluent = Fluent("indices.refresh", "refresh", "indices",
            Path("/_refresh"),
            Path("/{index}/_refresh", ("index", "list")));

        Assert.Equal("Indices index = null, ", fluent.DescriptorArguments());
        Assert.Null(fluent.SelectorArguments());
        Assert.Equal(".Index(index: index)", fluent.SelectorChainedDefaults());
    }

    [Fact]
    public void PinnedPart_WithPartlessRoute_StaysRequired()
    {
        var fluent = Fluent("indices.open", "open", "indices",
            Path("/_open"),
            Path("/{index}/_open", ("index", "list")));

        Assert.Equal("Indices index, ", fluent.DescriptorArguments());
        Assert.Equal("index: index", fluent.SelectorArguments());
        Assert.Null(fluent.SelectorChainedDefaults());
    }

    [Fact]
    public void OptionalPart_WithoutPartlessRoute_IsPassedToTheDescriptorConstructor()
    {
        var fluent = Fluent("indices.get_settings_by_name", "get_settings_by_name", "indices",
            Path("/_settings/{name}", ("name", "list")),
            Path("/{index}/_settings", ("index", "list")),
            Path("/{index}/_settings/{name}", ("index", "list"), ("name", "list")));

        Assert.Equal("Indices index, ", fluent.DescriptorArguments());
        Assert.Equal("index: index", fluent.SelectorArguments());
        Assert.Null(fluent.SelectorChainedDefaults());
    }

    [Fact]
    public void PinnedPart_IsUsedInsteadOfIndex()
    {
        var fluent = Fluent("indices.exists_alias", "exists_alias", "indices",
            Path("/_alias/{name}", ("name", "list")),
            Path("/{index}/_alias", ("index", "list")),
            Path("/{index}/_alias/{name}", ("index", "list"), ("name", "list")));

        Assert.Equal("Names name, ", fluent.DescriptorArguments());
        Assert.Equal("name: name", fluent.SelectorArguments());
    }

    [Fact]
    public void NullPin_PromotesNoPart()
    {
        var fluent = Fluent("snapshot.status", "status", "snapshot",
            Path("/_snapshot/_status"),
            Path("/_snapshot/{repository}/_status", ("repository", "string")),
            Path("/_snapshot/{repository}/{snapshot}/{index}/_status", ("repository", "string"), ("snapshot", "list"), ("index", "list")));

        Assert.Null(fluent.DescriptorArguments());
    }

    private static FluentMethod Fluent(string name, string method, string ns, params UrlPath[] paths) =>
        new ApiEndpoint
        {
            Name = name,
            Namespace = ns,
            MethodName = method,
            CsharpNames = new CsharpNames(name, method, ns),
            HttpMethods = new[] { "GET" },
            Url = new UrlInformation { AllPaths = new List<UrlPath>(paths) },
        }.HighLevelModel.Fluent;

    private static UrlPath Path(string path, params (string Name, string Type)[] parts) =>
        new(path, parts.Select(p => new UrlPart { Name = p.Name, Type = p.Type }).ToList(), null, null);
}
