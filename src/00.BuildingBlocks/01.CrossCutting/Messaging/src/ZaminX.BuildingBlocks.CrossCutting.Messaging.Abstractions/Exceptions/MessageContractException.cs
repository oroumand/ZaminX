namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Exceptions;

/// <summary>
/// Raised when a message payload or envelope violates the messaging contract.
/// <see cref="Code"/> carries a stable, non-sensitive reason code.
/// </summary>
public sealed class MessageContractException(string code, Exception? innerException = null)
    : Exception(code, innerException)
{
    public string Code { get; } = code;
}
