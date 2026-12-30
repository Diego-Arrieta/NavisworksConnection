#nullable enable
using System;
using System.Collections.Generic;
using NavisworksConnection.Contract;

namespace NavisworksConnection.Client.Properties
{
    /// <summary>Properties of Navisworks model items (the Properties panel content).</summary>
    public static class Properties
    {
        /// <summary>
        /// Returns every Navisworks property of an item, flattened as a list of readable
        /// <c>Category.Property = Value</c> entries. Each entry also exposes the internal category
        /// and property names, which are stable across UI languages.
        /// </summary>
        /// <param name="session">Navisworks session from Session.Connect.</param>
        /// <param name="item">Model item returned by Selection.Current, FindItems.ByProperty or another NavisworksConnection node.</param>
        /// <returns name="properties">Properties of the item.</returns>
        public static IList<PropertyItem> Get(NavisSession session, ModelItemRef item)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (item == null) throw new ArgumentNullException(nameof(item));

            var request = new PropertiesGetRequest { Path = item.PathCopy() };
            List<PropertyDto> dtos = session.Client.Call<List<PropertyDto>>(Operations.PropertiesGet, request);
            var result = new List<PropertyItem>(dtos.Count);
            foreach (PropertyDto dto in dtos)
            {
                result.Add(PropertyItem.FromDto(dto));
            }

            return result;
        }
    }
}
