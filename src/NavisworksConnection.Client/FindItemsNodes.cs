#nullable enable
using System;
using System.Collections.Generic;
using NavisworksConnection.Contract;

namespace NavisworksConnection.Client.FindItems
{
    /// <summary>
    /// Finds model items in Navisworks (the programmatic equivalent of Find Items).
    /// Searches run inside Navisworks, not in Dynamo, so they are fast on large models.
    /// </summary>
    public static class FindItems
    {
        /// <summary>
        /// Finds Navisworks items whose property equals the given value. <paramref name="category"/> and
        /// <paramref name="property"/> are the names shown in the Properties panel (for example
        /// category <c>Item</c>, property <c>Name</c>); internal Navisworks names are also accepted
        /// as a fallback. String comparison ignores case by default.
        /// </summary>
        /// <param name="session">Navisworks session from Session.Connect.</param>
        /// <param name="category">Property category, as shown in the Properties panel.</param>
        /// <param name="property">Property name, as shown in the Properties panel.</param>
        /// <param name="value">Value to match (display string).</param>
        /// <param name="ignoreCase">Ignore case when comparing strings.</param>
        /// <returns name="items">Matching model items.</returns>
        public static IList<ModelItemRef> ByProperty(
            NavisSession session,
            string category,
            string property,
            string value,
            bool ignoreCase = true)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (string.IsNullOrWhiteSpace(category)) throw new ArgumentException("Category cannot be empty. Use a category from the Properties panel, for example 'Item'.", nameof(category));
            if (string.IsNullOrWhiteSpace(property)) throw new ArgumentException("Property cannot be empty. Use a property from the Properties panel, for example 'Name'.", nameof(property));
            if (value == null) throw new ArgumentNullException(nameof(value));

            var request = new FindItemsByPropertyRequest
            {
                Category = category.Trim(),
                Property = property.Trim(),
                Value = value,
                IgnoreCase = ignoreCase
            };

            List<ModelItemRefDto> dtos = session.Client.Call<List<ModelItemRefDto>>(Operations.FindItemsByProperty, request);
            var result = new List<ModelItemRef>(dtos.Count);
            foreach (ModelItemRefDto dto in dtos)
            {
                result.Add(ModelItemRef.FromDto(dto));
            }

            return result;
        }
    }
}
