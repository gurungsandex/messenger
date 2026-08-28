using Messenger.Contracts;
using Xunit;

namespace Messenger.Client.Core.Tests;

public class MessengerApiExceptionTests
{
    [Fact]
    public void Constructor_MapsErrorDtoCodeAndMessage()
    {
        var error = new ErrorDto("LIC-402", "Seat limit exceeded", "corr-1");

        var ex = new MessengerApiException(error);

        Assert.Equal("LIC-402", ex.Code);
        Assert.Equal("Seat limit exceeded", ex.Message);
    }

    [Fact]
    public void Constructor_WithNullCorrelationId_StillMapsCodeAndMessage()
    {
        var error = new ErrorDto("NET-000", "Request failed with status 502.", null);

        var ex = new MessengerApiException(error);

        Assert.Equal("NET-000", ex.Code);
        Assert.Equal("Request failed with status 502.", ex.Message);
    }
}
