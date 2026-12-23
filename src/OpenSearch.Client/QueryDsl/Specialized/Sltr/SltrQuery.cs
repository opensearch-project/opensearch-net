/* SPDX-License-Identifier: Apache-2.0
*
* The OpenSearch Contributors require contributions made to
* this file be licensed under the Apache-2.0 license or a
* compatible open source license.
*/

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using OpenSearch.Net.Utf8Json;

namespace OpenSearch.Client;

/// <summary>Scores documents using the OpenSearch Learning to Rank plugin.</summary>
[InterfaceDataContract]
[ReadAs(typeof(SltrQuery))]
public interface ISltrQuery : IQuery
{
    /// <summary>The name of the stored model to apply.</summary>
    [DataMember(Name = "model")]
    string Model { get; set; }

    /// <summary>The name of the stored feature set to use when a model is not specified.</summary>
    [DataMember(Name = "featureset")]
    string FeatureSet { get; set; }

    /// <summary>The name of the feature store. When omitted, the default store is used.</summary>
    [DataMember(Name = "store")]
    string Store { get; set; }

    /// <summary>Parameters passed to the features. A null dictionary is treated as an empty object.</summary>
    [DataMember(Name = "params")]
    [JsonFormatter(typeof(VerbatimDictionaryKeysPreservingNullFormatter<string, object>))]
    Dictionary<string, object> Params { get; set; }

    /// <summary>The features to evaluate. Null entries are ignored. An empty list evaluates all features.</summary>
    [DataMember(Name = "active_features")]
    IEnumerable<string> ActiveFeatures { get; set; }

    /// <summary>Whether to cache feature scores for reuse during feature logging.</summary>
    [DataMember(Name = "cache")]
    bool? Cache { get; set; }
}

/// <inheritdoc cref="ISltrQuery" />
[DataContract]
public class SltrQuery : QueryBase, ISltrQuery
{
    private Dictionary<string, object> _params = new();
    private IEnumerable<string> _activeFeatures;

    /// <inheritdoc />
    public string Model { get; set; }

    /// <inheritdoc />
    public string FeatureSet { get; set; }

    /// <inheritdoc />
    public string Store { get; set; }

    /// <inheritdoc />
    public Dictionary<string, object> Params
    {
        get => _params;
        set => _params = value ?? new Dictionary<string, object>();
    }

    /// <inheritdoc />
    public IEnumerable<string> ActiveFeatures
    {
        get => _activeFeatures;
        set => _activeFeatures = FilterActiveFeatures(value);
    }

    /// <inheritdoc />
    public bool? Cache { get; set; }

    protected override bool Conditionless => IsConditionless(this);

    internal override void InternalWrapInContainer(IQueryContainer container) => container.Sltr = this;

    internal static bool IsConditionless(ISltrQuery query) =>
        string.IsNullOrEmpty(query.Model) && string.IsNullOrEmpty(query.FeatureSet);

    internal static IEnumerable<string> FilterActiveFeatures(IEnumerable<string> features) =>
        features?.Where(feature => feature != null).ToArray();
}

/// <inheritdoc cref="ISltrQuery" />
public class SltrQueryDescriptor<T> : QueryDescriptorBase<SltrQueryDescriptor<T>, ISltrQuery>, ISltrQuery
    where T : class
{
    string ISltrQuery.Model { get; set; }
    string ISltrQuery.FeatureSet { get; set; }
    string ISltrQuery.Store { get; set; }
    Dictionary<string, object> ISltrQuery.Params { get => _params; set => _params = value ?? new Dictionary<string, object>(); }
    IEnumerable<string> ISltrQuery.ActiveFeatures { get => _activeFeatures; set => _activeFeatures = SltrQuery.FilterActiveFeatures(value); }
    bool? ISltrQuery.Cache { get; set; }

    private Dictionary<string, object> _params = new();
    private IEnumerable<string> _activeFeatures;

    protected override bool Conditionless => SltrQuery.IsConditionless(this);

    /// <inheritdoc cref="ISltrQuery.Model" />
    public SltrQueryDescriptor<T> Model(string model) => Assign(model, (a, v) => a.Model = v);

    /// <inheritdoc cref="ISltrQuery.FeatureSet" />
    public SltrQueryDescriptor<T> FeatureSet(string featureSet) => Assign(featureSet, (a, v) => a.FeatureSet = v);

    /// <inheritdoc cref="ISltrQuery.Store" />
    public SltrQueryDescriptor<T> Store(string store) => Assign(store, (a, v) => a.Store = v);

    /// <inheritdoc cref="ISltrQuery.Params" />
    public SltrQueryDescriptor<T> Params(Dictionary<string, object> parameters) => Assign(parameters, (a, v) => a.Params = v);

    /// <inheritdoc cref="ISltrQuery.Params" />
    public SltrQueryDescriptor<T> Params(Func<FluentDictionary<string, object>, FluentDictionary<string, object>> selector) =>
        Assign(selector?.Invoke(new FluentDictionary<string, object>()), (a, v) => a.Params = v);

    /// <inheritdoc cref="ISltrQuery.ActiveFeatures" />
    public SltrQueryDescriptor<T> ActiveFeatures(IEnumerable<string> features) => Assign(features, (a, v) => a.ActiveFeatures = v);

    /// <inheritdoc cref="ISltrQuery.ActiveFeatures" />
    public SltrQueryDescriptor<T> ActiveFeatures(params string[] features) => ActiveFeatures((IEnumerable<string>)features);

    /// <inheritdoc cref="ISltrQuery.Cache" />
    public SltrQueryDescriptor<T> Cache(bool? cache = true) => Assign(cache, (a, v) => a.Cache = v);
}
