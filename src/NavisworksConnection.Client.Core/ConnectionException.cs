#nullable enable
using System;

namespace NavisworksConnection.Client.Core
{
    /// <summary>
    /// Error raised by the connection client. <see cref="Code"/> is one of
    /// <see cref="NavisworksConnection.Contract.ErrorCodes"/> and the exception message is actionable.
    /// </summary>
    public sealed class ConnectionException : Exception
    {
        public ConnectionException(string code, string message) : base(message)
        {
            Code = code;
        }

        public ConnectionException(string code, string message, Exception innerException) : base(message, innerException)
        {
            Code = code;
        }

        /// <summary>Machine-readable error code.</summary>
        public string Code { get; }
    }
}
