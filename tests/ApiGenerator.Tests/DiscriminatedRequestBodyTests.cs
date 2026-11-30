/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System.Linq;
using System.Threading.Tasks;
using ApiGenerator.Configuration.Overrides;
using ApiGenerator.Domain.Code.HighLevel.Models;
using ApiGenerator.Generator.Razor;
using NSwag;
using Xunit;

namespace ApiGenerator.Tests;

/// <summary>
/// A request body that is a <c>oneOf</c> with a <c>discriminator</c> generates one type per variant
/// instead of a single flattened request class.
/// </summary>
public class DiscriminatedRequestBodyTests
{
    [Fact]
    public async Task DiscriminatedBody_BecomesOneVariantPerSchema()
    {
        var op = await BuildOperation("test.put_shapes");

        var body = Assert.IsType<DiscriminatedBodyModel>(op.Request.Body);
        Assert.Empty(op.Request.Properties);
        Assert.Equal("PutShapesRequestBody", body.CsharpName);
        Assert.Equal("type", body.DiscriminatorWireName);
        Assert.Equal(new[] { "CIRCLE", "SQUARE" }, body.Variants.Select(v => v.Key));
        Assert.Equal(new[] { "test._common___ShapeBase" }, body.BaseSchemaIds);
    }

    [Fact]
    public async Task VariantKeepsBasePropertiesAndDropsDiscriminator()
    {
        var op = await BuildOperation("test.put_shapes");

        var circle = op.Request.Body!.Variants.Single(v => v.Key == "CIRCLE").Model;

        Assert.Equal(new[] { "label", "radius" }, circle.Properties.Select(p => p.WireName));
        Assert.Equal(new DiscriminatorValue("IPutShapesRequestBody", "Type", "CIRCLE"), circle.Discriminator);
    }

    [Fact]
    public async Task BodyWithoutDiscriminatorIsStillFlattened()
    {
        var op = await BuildOperation("test.put_plain");

        Assert.Null(op.Request.Body);
        Assert.Equal(new[] { "radius", "side" }, op.Request.Properties.Select(p => p.WireName));
    }

    [Fact]
    public async Task ClassifierReadsDiscriminatorValueFromAllOfMember()
    {
        var doc = await OpenApiDocument.FromJsonAsync(Spec);
        var classifier = new UnionClassifier(new SchemaCatalog(doc));

        var union = classifier.Classify("test.put_shapes___RequestBody",
            doc.Components.RequestBodies["test.put_shapes"].Content["application/json"].Schema);

        Assert.Equal(UnionEncoding.InternalDiscriminator, union.Encoding);
        Assert.Equal(new[] { "CIRCLE", "SQUARE" }, union.Variants.Select(v => v.Key));
    }

    [Theory]
    [InlineData("test.put_untyped")]
    [InlineData("test.put_quoted")]
    public async Task DiscriminatorValueNotInSpecOrUnsafeFallsBackToFlattening(string group)
    {
        var op = await BuildOperation(group);

        Assert.Null(op.Request.Body);
        Assert.NotEmpty(op.Request.Properties);
    }

    [Fact]
    public async Task DiscriminatorMappingIsUsedWhenVariantsHaveNoEnum()
    {
        var op = await BuildOperation("test.put_mapped");

        Assert.Equal(new[] { "a", "b" }, op.Request.Body!.Variants.Select(v => v.Key));
    }

    [Fact]
    public async Task AnyOfWithDiscriminatorIsTreatedLikeOneOf()
    {
        var op = await BuildOperation("test.put_anyof");

        Assert.Equal(new[] { "CIRCLE", "SQUARE" }, op.Request.Body!.Variants.Select(v => v.Key));
    }

    [Fact]
    public async Task InlineVariantFlatteningKeepsBaseProperties()
    {
        var op = await BuildOperation("test.put_inline");

        Assert.Null(op.Request.Body);
        Assert.Equal(new[] { "label", "type", "x" }, op.Request.Properties.Select(p => p.WireName));
    }

    [Fact]
    public async Task HtmlSpecialValueIsEmittedUnencoded()
    {
        var op = await BuildOperation("test.put_html");

        var variant = op.Request.Body!.Variants.First().Model;
        Assert.Equal("\"A&B<'>\"", variant.Discriminator!.Literal);
    }

    [Fact]
    public async Task MultiValueDiscriminatorEnumFallsBackToFlattening()
    {
        var op = await BuildOperation("test.put_multi");

        Assert.Null(op.Request.Body);
    }

    [Fact]
    public async Task DuplicateDiscriminatorKeyFailsGeneration()
    {
        var ex = await Assert.ThrowsAsync<System.InvalidOperationException>(() => BuildOperation("test.put_dup"));

        Assert.Contains("'same'", ex.Message);
    }

    private static async Task<OperationModel> BuildOperation(string group)
    {
        var doc = await OpenApiDocument.FromJsonAsync(Spec);
        var plugin = new TestPlugin();
        var resolver = ModelsGenerator.BuildResolverForTest(doc, plugin);
        var normalization = new SchemaNormalizer(resolver.Schemas).Normalize(doc);
        return OperationModel.Build(doc, group, "PutShapesRequest", "PutShapesResponse", plugin, resolver, normalization);
    }

    private sealed class TestPlugin : ModelOverridesBase
    {
        public override string Namespace => "test";
        public override string OutputFolder => "Test";
    }

    private const string Spec = """
        {
          "openapi": "3.0.1",
          "info": { "title": "Test", "version": "1.0.0" },
          "paths": {
            "/_shapes": {
              "put": {
                "operationId": "test.put_shapes.0",
                "x-operation-group": "test.put_shapes",
                "requestBody": { "$ref": "#/components/requestBodies/test.put_shapes" },
                "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } }
              }
            },
            "/_put_html": { "put": { "operationId": "test.put_html.0", "x-operation-group": "test.put_html", "requestBody": { "$ref": "#/components/requestBodies/test.put_html" }, "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } } } },
            "/_put_multi": { "put": { "operationId": "test.put_multi.0", "x-operation-group": "test.put_multi", "requestBody": { "$ref": "#/components/requestBodies/test.put_multi" }, "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } } } },
            "/_put_dup": { "put": { "operationId": "test.put_dup.0", "x-operation-group": "test.put_dup", "requestBody": { "$ref": "#/components/requestBodies/test.put_dup" }, "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } } } },
            "/_put_untyped": {
              "put": {
                "operationId": "test.put_untyped.0",
                "x-operation-group": "test.put_untyped",
                "requestBody": { "$ref": "#/components/requestBodies/test.put_untyped" },
                "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } }
              }
            },
            "/_put_quoted": {
              "put": {
                "operationId": "test.put_quoted.0",
                "x-operation-group": "test.put_quoted",
                "requestBody": { "$ref": "#/components/requestBodies/test.put_quoted" },
                "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } }
              }
            },
            "/_put_mapped": {
              "put": {
                "operationId": "test.put_mapped.0",
                "x-operation-group": "test.put_mapped",
                "requestBody": { "$ref": "#/components/requestBodies/test.put_mapped" },
                "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } }
              }
            },
            "/_put_anyof": {
              "put": {
                "operationId": "test.put_anyof.0",
                "x-operation-group": "test.put_anyof",
                "requestBody": { "$ref": "#/components/requestBodies/test.put_anyof" },
                "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } }
              }
            },
            "/_put_inline": {
              "put": {
                "operationId": "test.put_inline.0",
                "x-operation-group": "test.put_inline",
                "requestBody": { "$ref": "#/components/requestBodies/test.put_inline" },
                "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } }
              }
            },
            "/_plain": {
              "put": {
                "operationId": "test.put_plain.0",
                "x-operation-group": "test.put_plain",
                "requestBody": { "$ref": "#/components/requestBodies/test.put_plain" },
                "responses": { "200": { "content": { "application/json": { "schema": { "type": "object" } } } } }
              }
            }
          },
          "components": {
            "requestBodies": {
              "test.put_shapes": {
                "content": {
                  "application/json": {
                    "schema": {
                      "discriminator": { "propertyName": "type" },
                      "oneOf": [
                        { "$ref": "#/components/schemas/test._common___ShapeCircle" },
                        { "$ref": "#/components/schemas/test._common___ShapeSquare" }
                      ]
                    }
                  }
                }
              },
              "test.put_untyped": {
                "content": { "application/json": { "schema": { "discriminator": { "propertyName": "type" }, "oneOf": [ { "$ref": "#/components/schemas/test._common___UntypedA" }, { "$ref": "#/components/schemas/test._common___UntypedB" } ] } } }
              },
              "test.put_quoted": {
                "content": { "application/json": { "schema": { "discriminator": { "propertyName": "type" }, "oneOf": [ { "$ref": "#/components/schemas/test._common___QuotedA" }, { "$ref": "#/components/schemas/test._common___QuotedB" } ] } } }
              },
              "test.put_mapped": {
                "content": { "application/json": { "schema": { "discriminator": { "propertyName": "type", "mapping": { "a": "#/components/schemas/test._common___UntypedA", "b": "#/components/schemas/test._common___UntypedB" } }, "oneOf": [ { "$ref": "#/components/schemas/test._common___UntypedA" }, { "$ref": "#/components/schemas/test._common___UntypedB" } ] } } }
              },
              "test.put_anyof": {
                "content": { "application/json": { "schema": { "discriminator": { "propertyName": "type" }, "anyOf": [ { "$ref": "#/components/schemas/test._common___ShapeCircle" }, { "$ref": "#/components/schemas/test._common___ShapeSquare" } ] } } }
              },
              "test.put_inline": {
                "content": { "application/json": { "schema": { "discriminator": { "propertyName": "type" }, "oneOf": [ { "allOf": [ { "$ref": "#/components/schemas/test._common___ShapeBase" }, { "type": "object", "properties": { "type": { "type": "string", "enum": [ "X" ] }, "x": { "type": "integer" } } } ] } ] } } }
              },
              "test.put_html": {
                "content": { "application/json": { "schema": { "discriminator": { "propertyName": "type" }, "oneOf": [ { "$ref": "#/components/schemas/test._common___HtmlA" }, { "$ref": "#/components/schemas/test._common___HtmlB" } ] } } }
              },
              "test.put_multi": {
                "content": { "application/json": { "schema": { "discriminator": { "propertyName": "type" }, "oneOf": [ { "$ref": "#/components/schemas/test._common___MultiA" }, { "$ref": "#/components/schemas/test._common___UntypedB" } ] } } }
              },
              "test.put_dup": {
                "content": { "application/json": { "schema": { "discriminator": { "propertyName": "type" }, "oneOf": [ { "$ref": "#/components/schemas/test._common___DupA" }, { "$ref": "#/components/schemas/test._common___DupB" } ] } } }
              },
              "test.put_plain": {
                "content": {
                  "application/json": {
                    "schema": {
                      "oneOf": [
                        { "$ref": "#/components/schemas/test._common___PlainCircle" },
                        { "$ref": "#/components/schemas/test._common___PlainSquare" }
                      ]
                    }
                  }
                }
              }
            },
            "schemas": {
              "test._common___HtmlA": { "type": "object", "properties": { "type": { "type": "string", "enum": [ "A&B<'>" ] } } },
              "test._common___HtmlB": { "type": "object", "properties": { "type": { "type": "string", "enum": [ "plain" ] } } },
              "test._common___MultiA": { "type": "object", "properties": { "type": { "type": "string", "enum": [ "p", "q" ] }, "m": { "type": "integer" } } },
              "test._common___DupA": { "type": "object", "properties": { "type": { "type": "string", "enum": [ "same" ] } } },
              "test._common___DupB": { "type": "object", "properties": { "type": { "type": "string", "enum": [ "same" ] }, "b": { "type": "integer" } } },
              "test._common___ShapeBase": {
                "type": "object",
                "properties": { "label": { "type": "string" } },
                "required": [ "label" ]
              },
              "test._common___ShapeCircle": {
                "allOf": [
                  { "$ref": "#/components/schemas/test._common___ShapeBase" },
                  {
                    "type": "object",
                    "properties": {
                      "type": { "type": "string", "enum": [ "CIRCLE" ] },
                      "radius": { "type": "integer" }
                    },
                    "required": [ "type" ]
                  }
                ]
              },
              "test._common___ShapeSquare": {
                "allOf": [
                  { "$ref": "#/components/schemas/test._common___ShapeBase" },
                  {
                    "type": "object",
                    "properties": {
                      "type": { "type": "string", "enum": [ "SQUARE" ] },
                      "side": { "type": "integer" }
                    },
                    "required": [ "type" ]
                  }
                ]
              },
              "test._common___UntypedA": { "title": "Titled A", "type": "object", "properties": { "type": { "type": "string" }, "a": { "type": "integer" } } },
              "test._common___UntypedB": { "type": "object", "properties": { "type": { "type": "string" }, "b": { "type": "integer" } } },
              "test._common___QuotedA": { "type": "object", "properties": { "type": { "type": "string", "enum": [ "a\"b" ] }, "a": { "type": "integer" } } },
              "test._common___QuotedB": { "type": "object", "properties": { "type": { "type": "string", "enum": [ "c" ] }, "b": { "type": "integer" } } },
              "test._common___PlainCircle": { "type": "object", "properties": { "radius": { "type": "integer" } } },
              "test._common___PlainSquare": { "type": "object", "properties": { "side": { "type": "integer" } } }
            }
          }
        }
        """;
}
