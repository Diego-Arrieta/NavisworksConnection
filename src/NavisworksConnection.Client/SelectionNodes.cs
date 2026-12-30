#nullable enable
using System;
using System.Collections.Generic;
using NavisworksConnection.Contract;

namespace NavisworksConnection.Client.Selection
{
    /// <summary>Selection state of the Navisworks document.</summary>
    public static class Selection
    {
        /// <summary>
        /// Returns the items currently selected in Navisworks (what the user sees selected in the
        /// view and in the Selection Tree). Select in Navisworks, then re-run the graph.
        /// </summary>
        /// <param name="session">Navisworks session from Session.Connect.</param>
        /// <returns name="items">Selected model items, in selection order.</returns>
        public static IList<ModelItemRef> Current(NavisSession session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            List<ModelItemRefDto> dtos = session.Client.Call<List<ModelItemRefDto>>(Operations.SelectionCurrent);
            var result = new List<ModelItemRef>(dtos.Count);
            foreach (ModelItemRefDto dto in dtos)
            {
                result.Add(ModelItemRef.FromDto(dto));
            }

            return result;
        }
    }
}
