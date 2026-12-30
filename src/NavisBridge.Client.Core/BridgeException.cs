#nullable enable
using System;

namespace NavisBridge.Client.Core
{
    /// <summary>
    /// Error raised by the bridge client. <see cref="Code"/> is one of
    /// <see cref="NavisBridge.Contract.ErrorCodes"/> and the exception message is actionable.
    /// </summary>
    public sealed class BridgeException : Exception
    {
        public BridgeException(string code, string message) : base(message)
        {
            Code = code;
        }

        public BridgeException(string code, string message, Exception innerException) : base(message, innerException)
        {
            Code = code;
        }

        /// <summary>Machine-readable error code.</summary>
        public string Code { get; }
    }
}
