/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using ApiGenerator.Generator;
using Xunit;

namespace ApiGenerator.Tests;

public class AliasPathOrderTests
{
    [Fact]
    public void LiteralUsedOnlyByOnePath_CountsAsAlias()
    {
        string[] paths = ["/_settings", "/_settings/{name}", "/{index}/_settings", "/{index}/_settings/{name}", "/{index}/_setting/{name}"];

        Assert.Equal(0, ApiEndpointFactory.UniqueLiteralSegments("/{index}/_settings/{name}", paths));
        Assert.Equal(1, ApiEndpointFactory.UniqueLiteralSegments("/{index}/_setting/{name}", paths));
    }

    [Fact]
    public void ExtraLiteralSegment_CountsAsAlias()
    {
        string[] paths = ["/_nodes", "/_nodes/{node_id_or_metric}", "/_nodes/{node_id}/{metric}", "/_nodes/{node_id}/info/{metric}"];

        Assert.Equal(0, ApiEndpointFactory.UniqueLiteralSegments("/_nodes/{node_id}/{metric}", paths));
        Assert.Equal(1, ApiEndpointFactory.UniqueLiteralSegments("/_nodes/{node_id}/info/{metric}", paths));
    }
}
