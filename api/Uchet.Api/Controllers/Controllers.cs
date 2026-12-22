using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Uchet.Api.Models;
using Uchet.Api.Services;

namespace Uchet.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;
    public AuthController(AuthService auth) => _auth = auth;

    [HttpPost("login")]
    public IActionResult Login(LoginInput input)
    {
        var r = _auth.Login(input);
        if (!r.Ok) return BadRequest(new { errors = r.Errors });
        return Ok(new { token = r.Item, login = input.Login!.Trim() });
    }
}

[ApiController]
[Authorize]
[Route("api/devices")]
public class DevicesController : ControllerBase
{
    private readonly DeviceService _devices;
    public DevicesController(DeviceService devices) => _devices = devices;

    [HttpGet]
    public IActionResult List(string? q, string? type, string? status) =>
        Ok(_devices.Filter(q, type, status));

    [HttpPost]
    public IActionResult Add(DeviceInput input)
    {
        var r = _devices.Add(input);
        if (!r.Ok) return BadRequest(new { errors = r.Errors });
        return Ok(r.Item);
    }

    [HttpDelete("{inv}")]
    public IActionResult Remove(string inv)
    {
        var r = _devices.Remove(inv);
        if (!r.Ok) return BadRequest(new { errors = r.Errors });
        return Ok(new { removed = r.Item });
    }

    [HttpGet("csv")]
    public IActionResult Csv() =>
        File(System.Text.Encoding.UTF8.GetBytes(_devices.Csv()), "text/csv", "devices.csv");
}

[ApiController]
[Authorize]
[Route("api/requests")]
public class RequestsController : ControllerBase
{
    private readonly RequestService _requests;
    public RequestsController(RequestService requests) => _requests = requests;

    [HttpGet]
    public IActionResult List(string? q, string? status, string? priority) =>
        Ok(_requests.Filter(q, status, priority));

    [HttpPost]
    public IActionResult Add(RequestInput input)
    {
        var r = _requests.Add(input);
        if (!r.Ok) return BadRequest(new { errors = r.Errors });
        return Ok(r.Item);
    }

    [HttpPost("{number}/advance")]
    public IActionResult Advance(string number, [FromQuery] string? date)
    {
        var r = _requests.Advance(number, date);
        if (!r.Ok) return BadRequest(new { errors = r.Errors });
        return Ok(r.Item);
    }

    [HttpGet("csv")]
    public IActionResult Csv() =>
        File(System.Text.Encoding.UTF8.GetBytes(_requests.Csv()), "text/csv", "requests.csv");
}

[ApiController]
[Authorize]
[Route("api/stats")]
public class StatsController : ControllerBase
{
    private readonly StatsService _stats;
    public StatsController(StatsService stats) => _stats = stats;

    [HttpGet]
    public IActionResult Get() => Ok(_stats.Get());
}

[ApiController]
[Authorize]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly DemoData _demo;
    public AdminController(DemoData demo) => _demo = demo;

    [HttpPost("demo")]
    public IActionResult Demo()
    {
        _demo.Load();
        return Ok(new { ok = true });
    }

    [HttpPost("reset")]
    public IActionResult Reset()
    {
        _demo.Reset();
        return Ok(new { ok = true });
    }
}