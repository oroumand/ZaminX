using ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Exceptions;

namespace ZaminX.BuildingBlocks.CrossCutting.Messaging.Abstractions.Tests.Exceptions;

public class MessageContractExceptionTests
{
    [Fact]
    public void Code_Should_Be_The_Constructor_Argument()
    {
        var exception = new MessageContractException("MESSAGE_ENVELOPE_INVALID");

        Assert.Equal("MESSAGE_ENVELOPE_INVALID", exception.Code);
        Assert.Equal("MESSAGE_ENVELOPE_INVALID", exception.Message);
    }

    [Fact]
    public void Inner_Exception_Should_Be_Preserved()
    {
        var inner = new InvalidOperationException("boom");

        var exception = new MessageContractException("MESSAGE_JSON_INVALID", inner);

        Assert.Same(inner, exception.InnerException);
    }
}
