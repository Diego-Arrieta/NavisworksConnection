#nullable enable
using System;
using System.Collections.Generic;
using NavisworksConnection.Contract;

namespace NavisworksConnection.Client.SelectionSets
{
    /// <summary>Selection and search sets stored in the Navisworks document (the Sets panel).</summary>
    public static class SelectionSets
    {
        /// <summary>
        /// Creates a Navisworks selection set with the given items, or replaces the contents of an existing
        /// set with the same name (upsert): re-running the graph never duplicates sets. The result
        /// reports whether the set was <c>Created</c> or <c>Updated</c>.
        /// </summary>
        /// <param name="session">Navisworks session from Session.Connect.</param>
        /// <param name="name">Name of the set. An existing set with the same name (any case) is replaced.</param>
        /// <param name="items">Model items to store in the set.</param>
        /// <returns name="result">Created or updated set summary.</returns>
        public static SelectionSetResult Create(NavisSession session, string name, IList<ModelItemRef> items)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Selection set name cannot be empty.", nameof(name));
            if (items == null) throw new ArgumentNullException(nameof(items));

            var request = new SelectionSetsCreateRequest { Name = name.Trim() };
            foreach (ModelItemRef item in items)
            {
                if (item != null)
                {
                    request.Paths.Add(item.PathCopy());
                }
            }

            SelectionSetResultDto dto = session.Client.Call<SelectionSetResultDto>(Operations.SelectionSetsCreate, request);
            return new SelectionSetResult(dto.Name, dto.ItemCount, dto.Action);
        }

        /// <summary>
        /// Lists the Navisworks selection sets, search sets and folders stored in the document, in the order
        /// shown in the Sets panel.
        /// </summary>
        /// <param name="session">Navisworks session from Session.Connect.</param>
        /// <returns name="sets">Selection sets of the document.</returns>
        public static IList<SelectionSetInfo> List(NavisSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            List<SelectionSetInfoDto> dtos = session.Client.Call<List<SelectionSetInfoDto>>(Operations.SelectionSetsList);
            var result = new List<SelectionSetInfo>(dtos.Count);
            foreach (SelectionSetInfoDto dto in dtos)
            {
                result.Add(SelectionSetInfo.FromDto(dto));
            }

            return result;
        }
    }
}
