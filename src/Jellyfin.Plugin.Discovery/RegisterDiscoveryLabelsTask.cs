using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Discovery;

/// <summary>Register a separate, reversible web asset injection with File Transformation.</summary>
public sealed class RegisterDiscoveryLabelsTask(ILogger<RegisterDiscoveryLabelsTask> logger) : IScheduledTask
{
    public string Name => "Register Discovery Library Labels";
    public string Key => "Jellyfin.Plugin.Discovery.RegisterLabels";
    public string Description => "Add library names above Discovery's web cards.";
    public string Category => "Startup Services";

    private static readonly object Gate = new();
    private static bool _registered;

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() =>
        [new TaskTriggerInfo { Type = TaskTriggerInfoType.StartupTrigger }];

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
                        logger.LogInformation("Jellyfin Discovery registered library label web transformation.");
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
        // Discovery itself remains registered and can operate without labels.
        logger.LogError(lastError, "Discovery labels could not register. Check File Transformation.");
        throw new InvalidOperationException("Discovery label registration failed.", lastError);
    }

    private static void Register()
    {
        var ft = AssemblyLoadContext.All.SelectMany(c => c.Assemblies)
            .FirstOrDefault(a => a.GetName().Name == "Jellyfin.Plugin.FileTransformation")
            ?? throw new InvalidOperationException("File Transformation is not loaded.");
        var api = ft.GetType("Jellyfin.Plugin.FileTransformation.PluginInterface")
            ?? throw new InvalidOperationException("File Transformation extension API unavailable.");
        var register = api.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .SingleOrDefault(m => m.Name == "RegisterTransformation" && m.GetParameters().Length == 1)
            ?? throw new InvalidOperationException("RegisterTransformation unavailable.");
        var jsonType = register.GetParameters()[0].ParameterType;
        var parse = jsonType.GetMethod("Parse", BindingFlags.Public | BindingFlags.Static, [typeof(string)])
            ?? throw new InvalidOperationException("File Transformation payload parser unavailable.");
        var payload = JsonSerializer.Serialize(new
        {
            id = "b7f375f2-04be-4b55-bfc1-d0a53e979e96",
            fileNamePattern = "index.html",
            callbackAssembly = typeof(DiscoveryWebTransform).Assembly.FullName,
            callbackClass = typeof(DiscoveryWebTransform).FullName,
            callbackMethod = nameof(DiscoveryWebTransform.Transform)
        });
        register.Invoke(null, [parse.Invoke(null, [payload])]);
    }
}

public sealed class DiscoveryWebPatch
{
    public string? Contents { get; set; }
}

public static class DiscoveryWebTransform
{
    // Relative to Jellyfin's web/index.html. Also works behind a configured base URL.
    internal const string ScriptTag = "<script src=\"../MoooDiscovery/discovery-labels.js?v=1.0.1.0\" defer data-mooo-discovery-labels=\"true\"></script>";

    public static string Transform(DiscoveryWebPatch content)
    {
        var html = content.Contents ?? string.Empty;
        if (html.Contains("data-mooo-discovery-labels", StringComparison.OrdinalIgnoreCase))
            return html;
        var index = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        return index >= 0 ? html.Insert(index, ScriptTag) : html;
    }
}
