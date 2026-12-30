#nullable enable
using System;

namespace NavisBridge.Plugin.Operations
{
    /// <summary>An expected, user-actionable operation error mapped to an <see cref="ErrorCodes"/> value.</summary>
    internal sealed class BridgeOperationException : Exception
    {
        public BridgeOperationException(string code, string message) : base(message)
        {
            Code = code;
        }

        public string Code { get; }
    }
}
