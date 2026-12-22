using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Discovery;

// The Home Screen Sections public contract accepts a JObject from its own load
// context. Parse into that exact type rather than shipping a second JSON library.
public sealed class RegisterDiscoveryTask(ILogger<RegisterDiscoveryTask> logger) : IScheduledTask
{
    public string Name => "Register Jellyfin Discovery";
    public string Key => "Jellyfin.Plugin.Discovery.Register";
    public string Description => "Register the Discover Something New homepage section.";
    public string Category => "Startup Services";

    private static readonly object Gate = new();
    private static bool _registered;

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        yield return new TaskTriggerInfo { Type = TaskTriggerInfoType.StartupTrigger };
    }

    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        Exception? lastError = null;
        for (var attempt = 0; attempt < 12; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                lock (Gate)
                {
                    if (!_registered)
                    {
                        Register();
                        _registered = true;
                        logger.LogInformation("Jellyfin Discovery registered Discover Something New.");
                    }
                }
                progress.Report(100);
                return;
            }
            catch (Exception ex)
            {
                lastError = ex;
                if (attempt < 11)
                    await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }
        }
        logger.LogError(lastError, "Could not register Jellyfin Discovery. Install a compatible Home Screen Sections release and run this task again.");
        throw new InvalidOperationException("Home Screen Sections registration failed.", lastError);
    }

    private static void Register()
    {
        var hss = AssemblyLoadContext.All.SelectMany(c => c.Assemblies)
            .FirstOrDefault(a => a.GetName().Name == "Jellyfin.Plugin.HomeScreenSections")
            ?? throw new InvalidOperationException("Home Screen Sections is not loaded.");
        var api = hss.GetType("Jellyfin.Plugin.HomeScreenSections.PluginInterface")
            ?? throw new InvalidOperationException("Home Screen Sections extension API was not found.");
        var register = api.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .SingleOrDefault(m => m.Name == "RegisterSection" && m.GetParameters().Length == 1)
            ?? throw new InvalidOperationException("RegisterSection is not available.");
        var jsonType = register.GetParameters()[0].ParameterType;
        var parse = jsonType.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, [typeof(string)])
            ?? throw new InvalidOperationException("The section payload parser is unavailable.");

        var payload = JsonSerializer.Serialize(new
        {
            id = "b67c311e-93f1-4edd-a878-e2cc9c76924d",
            displayText = "Discover Something New",
            limit = 1,
            resultsAssembly = typeof(DiscoveryResults).Assembly.FullName,
            resultsClass = typeof(DiscoveryResults).FullName,
            resultsMethod = nameof(DiscoveryResults.GetResults)
        });
        var argument = parse.Invoke(null, [payload]);
        register.Invoke(null, [argument]);
    }
}
