using Microsoft.AspNetCore.Mvc;
using PharmaPlus.Application.Common.Interfaces;

namespace PharmaPlus.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class SystemController : ControllerBase
{
    private readonly IDateTimeProvider _dateTimeProvider;

    public SystemController(IDateTimeProvider dateTimeProvider)
    {
        _dateTimeProvider = dateTimeProvider;
    }

    [HttpGet("info")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetInfo()
    {
        return Ok(new
        {
            Product = "PharmaPlus Enterprise Pharmacy ERP & POS",
            Version = "1.0.0-alpha",
            UtcNow = _dateTimeProvider.UtcNow,
            SupportedLanguages = new[] { "ar", "en" }
        });
    }
}

