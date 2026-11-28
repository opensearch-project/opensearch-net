/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System.Collections.Generic;
using System.Linq;
using ApiGenerator.Domain.Code;
using ApiGenerator.Domain.Specification;
using Xunit;

namespace ApiGenerator.Tests;

public class LowLevelClientMethodsTests
{
    [Fact]
    public void PathsDifferingOnlyByPartName_EmitOneOverload()
    {
        var endpoint = CreateEndpoint("wlm.stats", "stats", "wlm",
            Path("/_wlm/stats"),
            Path("/_wlm/{node_id}/stats", "node_id"),
            Path("/_wlm/stats/{workload_group_id}", "workload_group_id"));

        var paths = endpoint.LowLevelClientMethods.Select(m => m.Path).ToList();

        Assert.Equal(new[] { "/_wlm/stats", "/_wlm/{node_id}/stats" }, paths);
    }

    [Fact]
    public void PathsWithDifferentMethodNames_AreAllKept()
    {
        var endpoint = CreateEndpoint("nodes.info", "info", "nodes",
            Path("/_nodes/{metric}", "metric"),
            Path("/_nodes/{node_id}", "node_id"));

        Assert.Equal(2, endpoint.LowLevelClientMethods.Count);
    }

    private static UrlPath Path(string path, params string[] parts) =>
        new(path, parts.Select(p => new UrlPart { Name = p, Type = "string" }).ToList(), null, null);

    private static ApiEndpoint CreateEndpoint(string name, string method, string ns, params UrlPath[] paths) =>
        new()
        {
            Name = name,
            Namespace = ns,
            MethodName = method,
            CsharpNames = new CsharpNames(name, method, ns),
            HttpMethods = new[] { "GET" },
            Url = new UrlInformation { AllPaths = new List<UrlPath>(paths) },
        };
}
