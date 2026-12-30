#nullable enable
using System.Globalization;
using Newtonsoft.Json;

namespace NavisBridge.Client.Core
{
    /// <summary>Shared serializer settings for the wire protocol.</summary>
    internal static class BridgeJson
    {
        public static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            Culture = CultureInfo.InvariantCulture,
            DateParseHandling = DateParseHandling.None,
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.None
        };

        public static string Serialize(object value) => JsonConvert.SerializeObject(value, Settings);

        public static T? Deserialize<T>(string? json) where T : class => json == null ? null : JsonConvert.DeserializeObject<T>(json, Settings);
    }
}
