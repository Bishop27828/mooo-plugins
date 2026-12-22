using System.Reflection;
using Jellyfin.Plugin.Discovery;
using Jellyfin.Plugin.HomeScreenSections;
using Microsoft.Extensions.Logging.Abstractions;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Querying;

static void Require(bool result, string message)
{
    if (!result) throw new Exception(message);
    Console.WriteLine("PASS: " + message);
}

var task = new RegisterDiscoveryTask(NullLogger<RegisterDiscoveryTask>.Instance);
await task.ExecuteAsync(new Progress<double>(), CancellationToken.None);
await task.ExecuteAsync(new Progress<double>(), CancellationToken.None);
var payload = PluginInterface.LastPayload ?? throw new Exception("No registration");
Require(PluginInterface.Calls == 1, "Registration is idempotent");
Require((string?)payload["displayText"] == "Discover Something New", "Title matches");
Require(Guid.TryParse((string?)payload["id"], out _), "Stable section GUID");
Require((string?)payload["resultsAssembly"] == typeof(DiscoveryResults).Assembly.FullName, "Handler assembly resolves");
Require((string?)payload["resultsClass"] == typeof(DiscoveryResults).FullName, "Handler class resolves");
var method = typeof(DiscoveryResults).GetMethod((string?)payload["resultsMethod"] ?? "");
Require(method?.ReturnType == typeof(QueryResult<BaseItemDto>), "HSS result type matches");
Require(method?.GetParameters().Single().ParameterType == typeof(DiscoveryPayload), "HSS payload type matches");
var kinds = typeof(DiscoveryResults).GetMethod("GetKinds", BindingFlags.NonPublic | BindingFlags.Static)!;
string Map(string value) => string.Join(",", ((Array)kinds.Invoke(null, [value])!).Cast<object>());
Require(Map("movies") == "Movie", "Movies select only movies");
Require(Map("tvshows") == "Series", "TV selects series, never episodes");
Require(Map("mixed") == "Movie,Series", "Mixed video selects films and series");
Require(Map("books").Contains("AudioBook"), "Audiobooks are supported");
Require(Map("unknown") == "", "Unknown libraries are skipped");
var initial = "<html><body>Hello</body></html>";
var transformed = DiscoveryWebTransform.Transform(new DiscoveryWebPatch { Contents = initial });
Require(transformed.Contains("data-mooo-discovery-labels"), "Index injects static label script");
Require(transformed.Contains("../MoooDiscovery/discovery-labels.js?v=1.0.1.0"), "Versioned relative label script URL");
Require(DiscoveryWebTransform.Transform(new DiscoveryWebPatch { Contents = transformed }) == transformed, "Label injection is idempotent");
Require(DiscoveryWebTransform.Transform(new DiscoveryWebPatch { Contents = "<html>" }) == "<html>", "Unknown markup is left unchanged");
Require(typeof(DiscoveryAssetsController).Assembly.GetManifestResourceNames().Contains("Jellyfin.Plugin.Discovery.Web.discovery-labels.js"), "Client asset embedded in DLL");
Console.WriteLine("All smoke tests passed. This exercises a mock HSS registrar, not a live Jellyfin server.");
