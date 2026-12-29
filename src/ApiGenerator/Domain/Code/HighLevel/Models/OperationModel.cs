/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ApiGenerator.Configuration.Overrides;
using ApiGenerator.Generator;
using NJsonSchema;
using NSwag;

namespace ApiGenerator.Domain.Code.HighLevel.Models;

/// <summary>
/// Resolves the request-body and success-response types for a single OpenAPI operation
/// (identified by its <c>x-operation-group</c>), plus any string enums those types reference.
/// The request/response are rendered as partials/response-classes, not the full model triple.
/// </summary>
public sealed class OperationModel
{
    public RequestModel Request { get; init; } = null!;
    public ResponseModel Response { get; init; } = null!;
    public IReadOnlyList<EnumModel> ReferencedEnums { get; init; } = new List<EnumModel>();

    /// <summary>
    /// The underlying <see cref="OperationGroupModel"/> with aggregated parameters,
    /// all 2xx responses, and diagnostics. Exposed for advanced consumers.
    /// </summary>
    public OperationGroupModel? GroupModel { get; init; }

    public static OperationModel Build(
        OpenApiDocument doc,
        string operationGroup,
        string requestCsharpName,
        string responseCsharpName,
        IModelOverrides registry,
        ModelTypeResolver resolver,
        NormalizationResult? normalization = null)
    {
        // Build the aggregated operation group model using the shared catalog
        var groupModel = OperationGroupModel.Build(doc, operationGroup, resolver.Schemas);

        var requestSchema = groupModel.RequestBodySchema
            ?? throw new InvalidOperationException($"Operation '{operationGroup}' has no JSON request body.");

        // URL path parameters are already emitted by the high-level request generator.
        // Skip any request-body property whose wire name matches a path parameter to avoid
        // generating a duplicate member on the merged partial interface (e.g. model_id declared
        // both as Id from the URL and as string from the request body).
        var pathParamNames = new HashSet<string>(
            groupModel.PathParameters.Select(p => p.Name),
            StringComparer.Ordinal);

        // A oneOf request body with a discriminator becomes one generated type per variant. Any other
        // oneOf/anyOf body (no discriminator) is flattened into a single request class, same as the
        // response side below.
        var discriminatedBody = TryBuildDiscriminatedBody(
            operationGroup, requestCsharpName, requestSchema, registry, resolver, normalization);
        var requestProps = discriminatedBody != null
            ? new List<ModelProperty>()
            : HasFlattenableComposition(requestSchema)
                ? FlattenCompositionProperties(requestSchema, resolver, normalization, skipWireNames: pathParamNames)
                : BuildProperties(requestSchema, resolver, skipWireNames: pathParamNames,
                    plugin: registry, operationGroup: operationGroup);
        var versionAdded = groupModel.VersionAdded;
        var request = new RequestModel(operationGroup + "___RequestBody", requestCsharpName, requestProps, versionAdded, discriminatedBody);

        var responseSchema = groupModel.PrimarySuccessResponse?.Schema;

        // oneOf/anyOf response: flatten all variants' properties into a single response class.
        // A bodyless success response (for example, 204) produces an empty response model.
        var responseProps = responseSchema == null
            ? new List<ModelProperty>()
            : HasFlattenableComposition(responseSchema)
                ? FlattenCompositionProperties(responseSchema, resolver, normalization, skipWireNames: null)
                : BuildProperties(responseSchema, resolver, skipWireNames: null, isResponse: true,
                    plugin: registry, operationGroup: operationGroup);
        var response = new ResponseModel(operationGroup + "___Response", responseCsharpName, responseProps, "ResponseBase", versionAdded);

        var enumRoots = responseSchema == null
            ? new[] { requestSchema }
            : new[] { requestSchema, responseSchema };
        var enums = CollectReferencedEnums(enumRoots, registry, resolver);

        return new OperationModel
        {
            Request = request,
            Response = response,
            ReferencedEnums = enums,
            GroupModel = groupModel
        };
    }

    /// <summary>
    /// Builds one <see cref="ObjectModel"/> per variant of a discriminated <c>oneOf</c>/<c>anyOf</c> body, or
    /// returns null (flatten) when the discriminator values cannot be read from the spec or a variant is inline.
    /// shortcut: an inline variant flattens the whole body; give inline variants a type when a spec needs it.
    /// </summary>
    private static DiscriminatedBodyModel? TryBuildDiscriminatedBody(
        string operationGroup, string requestCsharpName, JsonSchema requestSchema,
        IModelOverrides registry, ModelTypeResolver resolver, NormalizationResult? normalization)
    {
        if (normalization == null)
            return null;

        var union = new UnionClassifier(resolver.Schemas).TryClassify(operationGroup + "___RequestBody", requestSchema);
        if (union is not { Encoding: UnionEncoding.InternalDiscriminator, DiscriminatorProperty: { } discriminator }
            || !Regex.IsMatch(discriminator, "^[A-Za-z0-9_.-]+$")
            || union.Variants.Any(v => v.BodySchemaId == null || v.BodySchema == null || !IsSafeLiteral(v.Key)))
            return null;

        var duplicate = union.Variants.GroupBy(v => v.Key).Concat(union.Variants.GroupBy(v => v.BodySchemaId))
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate != null)
            throw new InvalidOperationException(
                $"Discriminated body of '{operationGroup}' repeats '{duplicate.Key}' across variants.");

        var bodyName = requestCsharpName + "Body";
        var discriminatorName = ToPascal(discriminator);
        var variants = new List<DiscriminatedVariant>();
        var baseIds = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var variant in union.Variants)
        {
            var schemaId = variant.BodySchemaId!;
            var props = new Dictionary<string, JsonSchema>(StringComparer.Ordinal);
            var required = new HashSet<string>(StringComparer.Ordinal);
            CollectEffectiveProperties(variant.BodySchema!, normalization, props, required, new HashSet<JsonSchema>(ReferenceEqualityComparer.Instance));
            CollectBaseSchemaIds(variant.BodySchema!, resolver.Schemas, baseIds);

            props.Remove(discriminator);
            var modelProps = NamespaceModel.BuildProperties(schemaId, props, required, registry, resolver);

            var model = new ObjectModel(schemaId, resolver.CsharpTypeName(schemaId), modelProps,
                normalization.IsExplicitlyOpen(schemaId),
                Discriminator: new DiscriminatorValue("I" + bodyName, discriminatorName, variant.Key));
            variants.Add(new DiscriminatedVariant(variant.Key, model));
        }

        return new DiscriminatedBodyModel(operationGroup + "___RequestBodyUnion", bodyName, requestCsharpName,
            discriminator, discriminatorName, variants, baseIds.ToList());
    }

    private static bool IsSafeLiteral(string value) =>
        value.All(c => c != '"' && c != '\\' && !char.IsControl(c));

    private static void CollectBaseSchemaIds(JsonSchema schema, SchemaCatalog catalog, ISet<string> ids)
    {
        foreach (var member in schema.ActualSchema.AllOf.Where(m => m.HasReference))
            if (catalog.TryGetId(member, out var id) && ids.Add(id!))
                CollectBaseSchemaIds(member, catalog, ids);
    }

    // Follows every allOf member so the $ref bases of inline variants are included.
    private static void CollectEffectiveProperties(
        JsonSchema schema, NormalizationResult? normalization,
        Dictionary<string, JsonSchema> props, HashSet<string> required, HashSet<JsonSchema> visited)
    {
        var actual = schema.ActualSchema;
        if (!visited.Add(actual))
            return;

        foreach (var member in actual.AllOf)
            CollectEffectiveProperties(member, normalization, props, required, visited);

        if (normalization != null && normalization.TryGetForSchema(actual, out var normalized))
        {
            foreach (var (name, property) in normalized.EffectiveProperties)
                props[name] = property;
            required.UnionWith(normalized.RequiredProperties);
        }
        else
        {
            foreach (var (name, property) in actual.Properties)
                props[name] = property;
            required.UnionWith(actual.RequiredProperties);
        }
    }

    // Properties defined on the hand-written WriteResponseBase; subclasses must not redeclare them.
    private static readonly HashSet<string> WriteResponseBasePropertyNames =
        new HashSet<string>(StringComparer.Ordinal)
        {
            "_id", "_index", "_primary_term", "result", "_seq_no", "_shards", "_type", "_version",
            "forced_refresh",
        };

    /// <summary>
    /// Wire names reserved by <c>ResponseBase</c> via <c>[DataMember]</c>:
    ///   <c>status</c>  → <c>int? StatusCode</c>
    ///   <c>error</c>   → <c>Error Error</c>
    /// A generated response property whose wire name matches one of these would collide with
    /// the base member's DataMember binding.  The fix: rename the C# property (e.g. "Status"
    /// → "OperationStatus") while keeping the original wire name in [DataMember(Name=...)],
    /// exactly as <c>ClusterHealthResponse</c> does for "status" vs <c>ResponseBase.StatusCode</c>.
    /// </summary>
    private static readonly Dictionary<string, string> ResponseBaseReservedWireNames =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // wire name → C# suffix to append when renaming (e.g. "Status" → "OperationStatus")
            { "status", "Operation" },
            { "error",  "Operation" },
        };

    /// <summary>
    /// Builds only the response for a no-body operation.
    /// Automatically detects <c>WriteResponseBase</c> from the spec schema ref.
    /// Now uses <see cref="OperationGroupModel"/> to collect all 2xx responses.
    /// </summary>
    public static ResponseModel BuildResponseOnly(
        OpenApiDocument doc,
        string operationGroup,
        string responseCsharpName,
        ModelTypeResolver resolver,
        IModelOverrides? plugin = null)
    {
        var groupModel = OperationGroupModel.Build(doc, operationGroup, resolver.Schemas);

        var (responseSchema, isWriteResponseBase) = ResolveSuccessResponseFromGroup(groupModel);
        var isNodesResponseBase = responseSchema != null && InheritsNodesResponseBase(responseSchema, resolver);
        var baseClass = isWriteResponseBase ? "WriteResponseBase" : isNodesResponseBase ? "NodesResponseBase" : "ResponseBase";

        IReadOnlyList<ModelProperty> responseProps;
        if (responseSchema == null)
        {
            responseProps = new List<ModelProperty>();
        }
        else if (isWriteResponseBase)
        {
            responseProps = BuildProperties(responseSchema, resolver,
                skipWireNames: WriteResponseBasePropertyNames, isResponse: true,
                plugin: plugin, operationGroup: operationGroup);
        }
        else
        {
            // The hand-written NodesResponseBase already declares _nodes.
            responseProps = BuildProperties(responseSchema, resolver,
                skipWireNames: isNodesResponseBase ? NodesResponseBasePropertyNames : null, isResponse: true,
                plugin: plugin, operationGroup: operationGroup);
        }

        return new ResponseModel(operationGroup + "___Response", responseCsharpName,
            responseProps, baseClass, groupModel.VersionAdded);
    }

    /// <summary>
    /// Resolves the primary success response from an OperationGroupModel.
    /// Detects WriteResponseBase from the $ref path.
    /// </summary>
    private static (JsonSchema? Schema, bool IsWriteResponseBase) ResolveSuccessResponseFromGroup(
        OperationGroupModel groupModel)
    {
        var response = groupModel.PrimarySuccessResponse;
        if (response?.Schema == null)
            return (null, false);

        var isWriteBase = response.ReferencePath?
            .EndsWith("/_common___WriteResponseBase", StringComparison.Ordinal) == true;
        return (response.Schema, isWriteBase);
    }

    // Properties defined on the hand-written NodesResponseBase; subclasses must not redeclare them.
    private static readonly HashSet<string> NodesResponseBasePropertyNames =
        new HashSet<string>(StringComparer.Ordinal) { "_nodes" };

    private static bool InheritsNodesResponseBase(JsonSchema schema, ModelTypeResolver resolver) =>
        schema.ActualSchema.AllOf.Any(member =>
            member.HasReference
            && resolver.TryGetSchemaId(member, out var id)
            && id == "nodes._common___NodesResponseBase");

    // The generated models have no base class, so the properties of every allOf member, $ref bases
    // included, belong to the model. Members are visited in order, so a derived schema's own
    // property overrides one of the same name from a base.
    private static void CollectAllOfProperties(
        JsonSchema schema, Dictionary<string, JsonSchemaProperty> props, HashSet<string> required,
        HashSet<JsonSchema> visited)
    {
        var actual = schema.ActualSchema;
        if (!visited.Add(actual))
            return;

        foreach (var member in actual.AllOf)
            CollectAllOfProperties(member, props, required, visited);

        foreach (var (name, property) in actual.Properties ?? new Dictionary<string, JsonSchemaProperty>())
            props[name] = property;
        required.UnionWith(actual.RequiredProperties ?? Enumerable.Empty<string>());
    }

    private static IReadOnlyList<ModelProperty> BuildProperties(
        JsonSchema schema, ModelTypeResolver resolver,
        HashSet<string>? skipWireNames = null,
        bool isResponse = false,
        IModelOverrides? plugin = null,
        string? operationGroup = null,
        string? bodySchemaId = null)
    {
        var allProperties = new Dictionary<string, JsonSchemaProperty>(StringComparer.Ordinal);
        var requiredNames = new HashSet<string>(StringComparer.Ordinal);
        CollectAllOfProperties(schema, allProperties, requiredNames, new HashSet<JsonSchema>(ReferenceEqualityComparer.Instance));

        return allProperties
            .Where(p => !p.Key.Contains('.'))
            .Where(p => skipWireNames == null || !skipWireNames.Contains(p.Key))
            .OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p =>
            {
                var wireName = p.Key;
                var csharpName = ToPascal(wireName);
                var typeRef = resolver.ResolveTypeRef(p.Value);
                var csharpType = typeRef.ToCsharp();
                var isRequired = requiredNames.Contains(wireName);

                // Property-level type override: per-plugin (operation-scoped) + global (schema-scoped)
                if (plugin != null && operationGroup != null)
                {
                    var overrideType = plugin.ResolvePropertyTypeOverride(operationGroup, wireName, bodySchemaId);
                    if (overrideType != null)
                        csharpType = overrideType;
                }

                string? jsonFormatterType = null;
                if (isResponse && ResponseBaseReservedWireNames.TryGetValue(wireName, out var prefix))
                {
                    csharpName = prefix + csharpName;
                    if (wireName == "status" && csharpType == "string")
                        jsonFormatterType = "IntStringFormatter";
                }

                return new ModelProperty(
                    WireName: wireName,
                    CsharpName: csharpName,
                    CsharpType: csharpType,
                    Type: typeRef,
                    IsRequired: isRequired,
                    Description: p.Value.ActualSchema.Description,
                    VersionAdded: null,
                    JsonFormatterType: jsonFormatterType);
            })
            .ToList();
    }

    private static IReadOnlyList<EnumModel> CollectReferencedEnums(
        IEnumerable<JsonSchema> roots, IModelOverrides registry, ModelTypeResolver resolver)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<EnumModel>();

        foreach (var root in roots)
            foreach (var prop in root.Properties ?? new Dictionary<string, JsonSchemaProperty>())
            {
                var s = prop.Value.ActualSchema;
                if (!s.IsEnum())
                    continue;
                if (!resolver.TryGetSchemaId(prop.Value, out var id))
                    continue;
                if (registry.MappedCsharpType(id) != null)
                    continue;
                if (!seen.Add(id))
                    continue;

                var members = s.GetEnumValues()
                    .Select(v => new EnumMember(v.Value, ToPascal(v.Alias ?? v.Value)))
                    .ToList();
                if (members.Count == 0)
                    continue;
                result.Add(new EnumModel(id, resolver.CsharpTypeName(id), members));
            }

        return result.OrderBy(t => t.CsharpName, StringComparer.Ordinal).ToList();
    }

    // Properties of a oneOf/anyOf with no top-level properties are merged into one type.
    private static bool HasFlattenableComposition(JsonSchema schema)
    {
        var actual = schema.ActualSchema;
        if ((actual.Properties?.Count ?? 0) > 0)
            return false;
        return actual.OneOf.Count > 0 || actual.AnyOf.Count > 0;
    }

    /// <summary>
    /// Flatten all oneOf/anyOf variants' properties into a single property list.
    /// Each variant's properties are merged; duplicates (by wire name) are kept from the first variant.
    /// All properties are nullable since only one variant's fields will be populated at runtime.
    /// </summary>
    private static IReadOnlyList<ModelProperty> FlattenCompositionProperties(
        JsonSchema schema, ModelTypeResolver resolver, NormalizationResult? normalization,
        HashSet<string>? skipWireNames)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var props = new List<ModelProperty>();
        var actual = schema.ActualSchema;
        var variants = actual.OneOf.Count > 0 ? actual.OneOf : actual.AnyOf;

        foreach (var variant in variants)
        {
            var variantProps = new Dictionary<string, JsonSchema>(StringComparer.Ordinal);
            CollectEffectiveProperties(variant, normalization, variantProps, new HashSet<string>(),
                new HashSet<JsonSchema>(ReferenceEqualityComparer.Instance));

            foreach (var p in variantProps.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                if (skipWireNames != null && skipWireNames.Contains(p.Key))
                    continue;
                if (!seen.Add(p.Key))
                    continue;
                var typeRef = resolver.ResolveTypeRef(p.Value);
                props.Add(new ModelProperty(
                    WireName: p.Key,
                    CsharpName: ToPascal(p.Key),
                    CsharpType: typeRef.ToCsharp(),
                    Type: typeRef,
                    IsRequired: false,
                    Description: p.Value.ActualSchema.Description,
                    VersionAdded: null));
            }
        }

        return props;
    }

    private static string ToPascal(string name) => NamingConventions.ToPascal(name);
}
