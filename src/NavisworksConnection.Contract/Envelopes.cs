#nullable enable
namespace NavisworksConnection.Contract
{
    /// <summary>Request envelope sent from the Dynamo client to the Navisworks plugin.</summary>
    public sealed class RequestEnvelope
    {
        /// <summary>Correlation identifier echoed back in the response.</summary>
        public int Id { get; set; }

        /// <summary>Operation identifier, see <see cref="Operations"/>.</summary>
        public string Op { get; set; } = "";

        /// <summary>Per-session token published by the plugin in the session descriptor.</summary>
        public string? Token { get; set; }

        /// <summary>Operation payload serialized as JSON, or null.</summary>
        public string? Payload { get; set; }
    }

    /// <summary>Response envelope sent from the Navisworks plugin to the Dynamo client.</summary>
    public sealed class ResponseEnvelope
    {
        /// <summary>Correlation identifier of the request.</summary>
        public int Id { get; set; }

        /// <summary>True when the operation completed.</summary>
        public bool Ok { get; set; }

        /// <summary>Operation result serialized as JSON, or null.</summary>
        public string? Result { get; set; }

        /// <summary>Error information when <see cref="Ok"/> is false.</summary>
        public ErrorInfo? Error { get; set; }
    }

    /// <summary>Structured error returned by the plugin.</summary>
    public sealed class ErrorInfo
    {
        /// <summary>Machine-readable error code, see <see cref="ErrorCodes"/>.</summary>
        public string Code { get; set; } = "";

        /// <summary>Human-readable, actionable message.</summary>
        public string Message { get; set; } = "";
    }

    /// <summary>Error codes used by the connection.</summary>
    public static class ErrorCodes
    {
        public const string Unauthorized = "unauthorized";
        public const string UnknownOperation = "unknown_operation";
        public const string InvalidPayload = "invalid_payload";
        public const string NoDocument = "no_document";
        public const string InvalidReference = "invalid_reference";
        public const string Internal = "internal";

        // Client-side only (never sent by the plugin).
        public const string NoSession = "no_session";
        public const string AmbiguousSession = "ambiguous_session";
        public const string Disconnected = "disconnected";
    }
}
