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
    public void PathsDifferingOnlyByPartName_EmitOneMethodWithAllPartsOptional()
    {
        var method = Assert.Single(WlmStats().LowLevelClientMethods);

        Assert.Equal(
            "string nodeId = null, string workloadGroupId = null, StatsRequestParameters requestParameters = null",
            method.Arguments);
    }

    [Fact]
    public void PathsDifferingOnlyByPartName_KeepEveryPathReachable()
    {
        var method = Assert.Single(WlmStats().LowLevelClientMethods);

        Assert.Equal(
            "nodeId == null && workloadGroupId == null ? \"_wlm/stats\" : "
            + "nodeId != null && workloadGroupId == null ? Url($\"_wlm/{nodeId:nodeId}/stats\") : "
            + "nodeId == null && workloadGroupId != null ? Url($\"_wlm/stats/{workloadGroupId:workloadGroupId}\") : "
            + "nodeId != null && workloadGroupId != null ? Url($\"_wlm/{nodeId:nodeId}/stats/{workloadGroupId:workloadGroupId}\") : "
            + "throw new ArgumentException(\"No path of Stats takes exactly the given parts (node_id, workload_group_id)\")",
            method.UrlInCode);
    }

    private static ApiEndpoint WlmStats() =>
        CreateEndpoint("wlm.stats", "stats", "wlm",
            Path("/_wlm/stats"),
            Path("/_wlm/{node_id}/stats", "node_id"),
            Path("/_wlm/stats/{workload_group_id}", "workload_group_id"),
            Path("/_wlm/{node_id}/stats/{workload_group_id}", "node_id", "workload_group_id"));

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
