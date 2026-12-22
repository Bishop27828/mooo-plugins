using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace Jellyfin.Plugin.Discovery;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    public bool UnwatchedOnly { get; set; } = false;
    // Empty means every supported, permitted library.
    public string[] IncludedLibraryIds { get; set; } = [];
}

public sealed class Plugin : BasePlugin<PluginConfiguration>
{
    public override Guid Id => new("e41974d7-2462-4ddd-a53e-de22c42b17a9");
    public override string Name => "Jellyfin Discovery";
    public override string Description => "One random recommendation from each available media library.";
    internal static Plugin? Instance { get; private set; }

    public Plugin(IApplicationPaths paths, IXmlSerializer serializer) : base(paths, serializer)
    {
        Instance = this;
    }
}
