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
*   http://www.apache.org/licenses/LICENSE-2.0
*
*  Unless required by applicable law or agreed to in writing,
*  software distributed under the License is distributed on an
*  "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
*  KIND, either express or implied.  See the License for the
*  specific language governing permissions and limitations
*  under the License.
*/

using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ApiGenerator.Domain.Specification;
using SemanticVersioning;

namespace ApiGenerator.Domain.Code.LowLevel
{
    public class LowLevelClientMethod
    {
        public CsharpNames CsharpNames { get; set; }

        public string Arguments { get; set; }
        public string OfficialDocumentationLink { get; set; }

        public Stability Stability { get; set; }
        public string PerPathMethodName { get; set; }
        public string HttpMethod { get; set; }

        public Deprecation Deprecation { get; set; }
        public UrlInformation Url { get; set; }
        public bool HasBody { get; set; }
        public IEnumerable<UrlPart> Parts { get; set; }
        public string Path { get; set; }

        public Version VersionAdded { get; set; }

        public IReadOnlyList<LowLevelClientMethod> PathVariants { get; set; }

        public string PathsForDocs => PathVariants == null ? Path : string.Join(", ", PathVariants.Select(v => v.Path));

        // shortcut: HttpMethod, Deprecation and VersionAdded come from the first path, upgrade if paths of one group differ.
        public static LowLevelClientMethod Merge(IReadOnlyList<LowLevelClientMethod> variants, string parametersName)
        {
            var first = variants[0];
            var parts = variants.SelectMany(v => v.Parts).DistinctBy(p => p.Name).OrderBy(p => p.Name == "body").ToList();
            var args = parts
                .Select(p => (p.Type == "enum" ? p.LowLevelTypeName + "?" : p.LowLevelTypeName) + " " + p.NameAsArgument + " = null")
                .Concat(new[] { parametersName + " requestParameters = null" });

            return new LowLevelClientMethod
            {
                Arguments = string.Join(", ", args),
                MapsApiArguments = string.Join(", ", parts.Select(p => p.Name)),
                CsharpNames = first.CsharpNames,
                PerPathMethodName = first.PerPathMethodName,
                HttpMethod = first.HttpMethod,
                OfficialDocumentationLink = first.OfficialDocumentationLink,
                Stability = first.Stability,
                Deprecation = first.Deprecation,
                Path = first.Path,
                Parts = parts,
                Url = first.Url,
                HasBody = first.HasBody,
                VersionAdded = first.VersionAdded,
                PathVariants = variants,
            };
        }

        public string UrlInCode
        {
            get
            {
                if (PathVariants != null)
                    return PathSelectionInCode();

                var url = Path.TrimStart('/');
                var options = Url.AllPaths.SelectMany(p => p.Parts).Select(p => p.Name).Distinct();

                var pattern = string.Join("|", options);
                var urlCode = $"\"{url}\"";
                if (!Path.Contains('{'))
                    return urlCode;

                var patchedUrl = Regex.Replace(url, "{(" + pattern + ")}", m =>
                {
                    var arg = m.Groups[^1].Value.ToCamelCase();
                    return $"{{{arg}:{arg}}}";
                });
                return $"Url($\"{patchedUrl}\")";
            }
        }

        // Picks the path whose parts are exactly the ones that are set.
        private string PathSelectionInCode()
        {
            var names = Parts.Where(p => p.Name != "body").Select(p => p.Name).ToList();
            var branches = PathVariants.Select(v =>
            {
                var used = v.Parts.Select(p => p.Name).ToHashSet();
                var condition = string.Join(" && ", Parts.Where(p => names.Contains(p.Name)).Select(p => p.NameAsArgument + (used.Contains(p.Name) ? " != null" : " == null")));
                return $"{condition} ? {v.UrlInCode} : ";
            });
            var error = $"\"No path of {PerPathMethodName} takes exactly the given parts ({string.Join(", ", names)})\"";
            return string.Concat(branches) + $"throw new ArgumentException({error})";
        }

        public string MapsApiArguments { get; set; }
    }
}
