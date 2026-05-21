using Microsoft.AspNetCore.Mvc;

namespace DockerAspNetCore.Controllers;

[ApiController]
[Route("[controller]")]
public class HealthController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            Status = "Healthy",
            Timestamp = DateTime.UtcNow,
            Service = "DockerAspNetCore",
            Version = "1.0.0",
            Environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"
        });
    }

    [HttpGet("ready")]
    public IActionResult Ready()
    {
        return Ok(new { Ready = true });
    }

    [HttpGet("live")]
    public IActionResult Live()
    {
        return Ok(new { Live = true });
    }
}