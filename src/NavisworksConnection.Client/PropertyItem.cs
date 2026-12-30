#nullable enable
using Autodesk.DesignScript.Runtime;
using NavisworksConnection.Contract;

namespace NavisworksConnection.Client
{
    /// <summary>One property of a Navisworks item, flattened from the category/property hierarchy.</summary>
    [IsVisibleInDynamoLibrary(false)]
    public sealed class PropertyItem
    {
        internal PropertyItem(string category, string categoryInternal, string property, string propertyInternal, string value)
        {
            Category = category;
            CategoryInternal = categoryInternal;
            Property = property;
            PropertyInternal = propertyInternal;
            Value = value;
        }

        /// <summary>Category as shown in the Properties panel (for example <c>Item</c>).</summary>
        public string Category { get; }

        /// <summary>Internal category name (stable across UI languages).</summary>
        public string CategoryInternal { get; }

        /// <summary>Property as shown in the Properties panel (for example <c>Name</c>).</summary>
        public string Property { get; }

        /// <summary>Internal property name (stable across UI languages).</summary>
        public string PropertyInternal { get; }

        /// <summary>Display value of the property.</summary>
        public string Value { get; }

        internal static PropertyItem FromDto(PropertyDto dto)
        {
            return new PropertyItem(
                dto.Category ?? "",
                dto.CategoryInternal ?? "",
                dto.Property ?? "",
                dto.PropertyInternal ?? "",
                dto.Value ?? "");
        }

        /// <summary>Readable name shown by Dynamo Watch nodes: <c>Category.Property = Value</c>.</summary>
        public override string ToString()
        {
            return Category + "." + Property + " = " + Value;
        }
    }
}
