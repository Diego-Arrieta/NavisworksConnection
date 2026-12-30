#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using Autodesk.Navisworks.Api;
using NavisworksConnection.Contract;
using Newtonsoft.Json;
using NwApplication = Autodesk.Navisworks.Api.Application;
using NwDocument = Autodesk.Navisworks.Api.Document;
using ConnectionOps = NavisworksConnection.Contract.Operations;

namespace NavisworksConnection.Plugin.Operations
{
    /// <summary>
    /// Navisworks API operations (F1). Every method runs on the UI thread (see OperationRouter).
    /// </summary>
    internal static class ConnectionOperations
    {
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            Culture = CultureInfo.InvariantCulture,
            DateParseHandling = DateParseHandling.None,
            NullValueHandling = NullValueHandling.Ignore
        };

        public static SessionInfoDto Ping()
        {
            NwDocument? doc = NwApplication.ActiveDocument;
            return new SessionInfoDto
            {
                PluginVersion = PluginInfo.Version,
                ApiVersion = typeof(NwApplication).Assembly.GetName().Version?.ToString() ?? "",
                Pid = Process.GetCurrentProcess().Id,
                HasDocument = doc != null,
                DocumentTitle = doc == null ? "" : doc.Title ?? "",
                DocumentFileName = doc == null ? "" : doc.FileName ?? "",
                DocumentStamp = doc == null ? "" : ComputeStamp(doc)
            };
        }

        public static DocumentInfoDto DocumentInfo()
        {
            NwDocument doc = RequireDocument();
            var dto = new DocumentInfoDto
            {
                Title = doc.Title ?? "",
                FileName = doc.FileName ?? "",
                Units = doc.Units.ToString(),
                Stamp = ComputeStamp(doc),
                ModelCount = doc.Models.Count
            };

            foreach (Model model in doc.Models)
            {
                dto.Models.Add(new ModelInfoDto
                {
                    FileName = model.FileName ?? "",
                    SourceFileName = model.SourceFileName ?? "",
                    Creator = model.Creator ?? "",
                    Units = model.Units.ToString()
                });
            }

            return dto;
        }

        public static List<ModelItemRefDto> SelectionCurrent()
        {
            NwDocument doc = RequireDocument();
            var refs = new List<ModelItemRefDto>();
            foreach (ModelItem item in doc.CurrentSelection.SelectedItems)
            {
                refs.Add(ToRef(doc, item));
            }

            return refs;
        }

        public static List<ModelItemRefDto> FindItemsByProperty(string? payload)
        {
            FindItemsByPropertyRequest request = DeserializePayload<FindItemsByPropertyRequest>(payload, ConnectionOps.FindItemsByProperty);
            if (string.IsNullOrWhiteSpace(request.Category))
            {
                throw new ConnectionOperationException(ErrorCodes.InvalidPayload, "Category is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Property))
            {
                throw new ConnectionOperationException(ErrorCodes.InvalidPayload, "Property is required.");
            }

            NwDocument doc = RequireDocument();

            // Display names first (what the user sees in the Properties panel); internal names as fallback.
            ModelItemCollection? found = FindByNames(doc, request, useDisplayNames: true);
            if (found == null || found.Count == 0)
            {
                ModelItemCollection? byInternalName = FindByNames(doc, request, useDisplayNames: false);
                if (byInternalName != null && byInternalName.Count > 0)
                {
                    found = byInternalName;
                }
            }

            var refs = new List<ModelItemRefDto>();
            if (found != null)
            {
                foreach (ModelItem item in found)
                {
                    refs.Add(ToRef(doc, item));
                }
            }

            return refs;
        }

        public static List<PropertyDto> PropertiesGet(string? payload)
        {
            PropertiesGetRequest request = DeserializePayload<PropertiesGetRequest>(payload, ConnectionOps.PropertiesGet);
            NwDocument doc = RequireDocument();
            ModelItem item = ResolveItem(doc, request.Path);

            var result = new List<PropertyDto>();
            foreach (PropertyCategory category in item.PropertyCategories)
            {
                foreach (DataProperty property in category.Properties)
                {
                    result.Add(new PropertyDto
                    {
                        Category = category.DisplayName ?? category.Name ?? "",
                        CategoryInternal = category.Name ?? "",
                        Property = property.DisplayName ?? property.Name ?? "",
                        PropertyInternal = property.Name ?? "",
                        Value = FormatValue(property.Value)
                    });
                }
            }

            return result;
        }

        public static SelectionSetResultDto SelectionSetsCreate(string? payload)
        {
            SelectionSetsCreateRequest request = DeserializePayload<SelectionSetsCreateRequest>(payload, ConnectionOps.SelectionSetsCreate);
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new ConnectionOperationException(ErrorCodes.InvalidPayload, "Selection set name is required.");
            }

            string name = request.Name.Trim();
            NwDocument doc = RequireDocument();

            ModelItemCollection collection = doc.Models.CreateCollection();
            foreach (int[] path in request.Paths ?? new List<int[]>())
            {
                ModelItem item = ResolveItem(doc, path);
                if (!collection.Contains(item))
                {
                    collection.Add(item);
                }
            }

            // Upsert: replace an existing set with the same name so re-running the graph never duplicates.
            SavedItem? existing = null;
            SavedItemCollection savedItems = doc.SelectionSets.Value;
            for (int i = 0; i < savedItems.Count; i++)
            {
                SavedItem candidate = savedItems[i];
                if (!candidate.IsGroup && string.Equals(candidate.DisplayName, name, StringComparison.OrdinalIgnoreCase))
                {
                    existing = candidate;
                    break;
                }
            }

            string action = "Created";
            if (existing != null)
            {
                doc.SelectionSets.Remove(existing);
                action = "Updated";
            }

            // AddCopy inserts at the end of the root folder; the copy has no name until EditDisplayName.
            int before = doc.SelectionSets.Value.Count;
            doc.SelectionSets.AddCopy(new SelectionSet(collection));
            SavedItemCollection after = doc.SelectionSets.Value;
            if (after.Count > before)
            {
                doc.SelectionSets.EditDisplayName(after[after.Count - 1], name);
            }

            return new SelectionSetResultDto
            {
                Name = name,
                ItemCount = collection.Count,
                Action = action
            };
        }

        public static List<SelectionSetInfoDto> SelectionSetsList()
        {
            NwDocument doc = RequireDocument();
            var result = new List<SelectionSetInfoDto>();
            SavedItemCollection savedItems = doc.SelectionSets.Value;
            for (int i = 0; i < savedItems.Count; i++)
            {
                SavedItem item = savedItems[i];
                string kind;
                if (item is SelectionSet set)
                {
                    kind = set.HasSearch ? "Search Set" : "Selection Set";
                }
                else if (item.IsGroup)
                {
                    kind = "Folder";
                }
                else
                {
                    kind = "Other";
                }

                result.Add(new SelectionSetInfoDto
                {
                    Name = item.DisplayName ?? "",
                    Kind = kind
                });
            }

            return result;
        }

        private static ModelItemCollection? FindByNames(NwDocument doc, FindItemsByPropertyRequest request, bool useDisplayNames)
        {
            try
            {
                SearchCondition condition = useDisplayNames
                    ? SearchCondition.HasPropertyByDisplayName(request.Category, request.Property)
                    : SearchCondition.HasPropertyByName(request.Category, request.Property);

                condition = condition.EqualValue(VariantData.FromDisplayString(request.Value ?? ""));
                if (request.IgnoreCase)
                {
                    condition = condition.IgnoreStringValueCase();
                }

                var search = new Search { Locations = SearchLocations.DescendantsAndSelf };
                search.Selection.SelectAll();
                search.SearchConditions.Add(condition);
                return search.FindAll(doc, false);
            }
            catch (Exception)
            {
                // An unknown category/property name makes the native search throw: treat as no matches
                // so the display-name attempt can fall back to the internal-name attempt.
                return null;
            }
        }

        private static ModelItemRefDto ToRef(NwDocument doc, ModelItem item)
        {
            int[] path;
            try
            {
                path = new List<int>(doc.Models.CreateIndexPath(item)).ToArray();
            }
            catch (Exception)
            {
                path = Array.Empty<int>();
            }

            return new ModelItemRefDto
            {
                Path = path,
                DisplayName = item.DisplayName ?? "",
                ClassName = item.ClassName ?? "",
                ClassDisplayName = item.ClassDisplayName ?? "",
                InstanceGuid = item.InstanceGuid == Guid.Empty ? "" : item.InstanceGuid.ToString("D")
            };
        }

        private static ModelItem ResolveItem(NwDocument doc, int[]? path)
        {
            if (path == null || path.Length == 0)
            {
                throw new ConnectionOperationException(ErrorCodes.InvalidReference, "Model item reference is empty.");
            }

            ModelItem? item;
            try
            {
                item = doc.Models.ResolveIndexPath(path);
            }
            catch (Exception ex)
            {
                throw new ConnectionOperationException(
                    ErrorCodes.InvalidReference,
                    "Model item reference is not valid in the active document. The model may have been reloaded; re-run the upstream nodes. " + ex.Message);
            }

            if (item == null)
            {
                throw new ConnectionOperationException(
                    ErrorCodes.InvalidReference,
                    "Model item reference is no longer valid in the active document. The model may have been reloaded; re-run the upstream nodes.");
            }

            return item;
        }

        private static NwDocument RequireDocument()
        {
            NwDocument? doc = NwApplication.ActiveDocument;
            if (doc == null)
            {
                throw new ConnectionOperationException(
                    ErrorCodes.NoDocument,
                    "No active document in Navisworks. Open or create a document and run the graph again.");
            }

            return doc;
        }

        private static T DeserializePayload<T>(string? payload, string operation) where T : class
        {
            if (payload == null || payload.Length == 0)
            {
                throw new ConnectionOperationException(ErrorCodes.InvalidPayload, "Operation '" + operation + "' requires a payload.");
            }

            try
            {
                T? value = JsonConvert.DeserializeObject<T>(payload, JsonSettings);
                if (value == null)
                {
                    throw new ConnectionOperationException(ErrorCodes.InvalidPayload, "Operation '" + operation + "' received an empty payload.");
                }

                return value;
            }
            catch (JsonException ex)
            {
                throw new ConnectionOperationException(ErrorCodes.InvalidPayload, "Operation '" + operation + "' received an invalid payload: " + ex.Message);
            }
        }

        private static string FormatValue(VariantData? value)
        {
            if (value == null)
            {
                return "";
            }

            try
            {
                return value.ToDisplayString();
            }
            catch (Exception)
            {
                return "";
            }
        }

        private static string ComputeStamp(NwDocument doc)
        {
            string identity = string.IsNullOrEmpty(doc.FileName) ? doc.Title ?? "" : doc.FileName;
            return identity + "|" + doc.Models.Count.ToString(CultureInfo.InvariantCulture);
        }
    }
}
