#nullable enable
using System;

namespace NavisworksConnection.Plugin.Operations
{
    /// <summary>An expected, user-actionable operation error mapped to an <see cref="ErrorCodes"/> value.</summary>
    internal sealed class ConnectionOperationException : Exception
    {
        public ConnectionOperationException(string code, string message) : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
