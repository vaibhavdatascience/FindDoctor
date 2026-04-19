using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FindDoctor.Web.Pages;

/// <summary>
/// Index page model for the chat UI.
/// Most logic is handled by the /api/chat endpoint.
/// </summary>
public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(ILogger<IndexModel> logger)
    {
        _logger = logger;
    }

    public void OnGet()
    {
        // The page model remains intentionally thin because chat behavior is API-
        // first. This handler records page access telemetry and leaves all search
        // intelligence to the backend orchestrator endpoint.
        _logger.LogInformation("Chat page loaded");
    }
}
