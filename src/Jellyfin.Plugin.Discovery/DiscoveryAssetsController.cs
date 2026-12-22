using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.Discovery;

/// <summary>Serves one static client script; does not expose any library or user data.</summary>
[ApiController]
[Route("MoooDiscovery")]
public sealed class DiscoveryAssetsController : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("discovery-labels.js")]
    [Produces("application/javascript")]
    public IActionResult Script()
    {
        var stream = typeof(DiscoveryAssetsController).Assembly.GetManifestResourceStream(
            "Jellyfin.Plugin.Discovery.Web.discovery-labels.js");
        if (stream is null)
            return NotFound();
        Response.Headers.CacheControl = "no-cache";
        return File(stream, "application/javascript");
    }
}
