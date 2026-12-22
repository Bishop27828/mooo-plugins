using Newtonsoft.Json.Linq;
namespace Jellyfin.Plugin.HomeScreenSections;
public static class PluginInterface
{
    public static JObject? LastPayload { get; private set; }
    public static int Calls { get; private set; }
    public static void RegisterSection(JObject payload)
    {
        LastPayload = payload;
        Calls++;
    }
}
