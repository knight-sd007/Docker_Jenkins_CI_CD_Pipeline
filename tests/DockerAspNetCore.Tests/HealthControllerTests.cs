using DockerAspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace DockerAspNetCore.Tests;

public class HealthControllerTests
{
    private readonly HealthController _controller;

    public HealthControllerTests()
    {
        _controller = new HealthController();
    }

    [Fact]
    public void Get_ReturnsOkResultWithHealthyStatus()
    {
        // Act
        var result = _controller.Get() as OkObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);

        dynamic data = result.Value!;
        Assert.NotNull(data);
    }

    [Fact]
    public void Ready_ReturnsOkResultWithTrue()
    {
        // Act
        var result = _controller.Ready() as OkObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
    }

    [Fact]
    public void Live_ReturnsOkResultWithTrue()
    {
        // Act
        var result = _controller.Live() as OkObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
    }
}
