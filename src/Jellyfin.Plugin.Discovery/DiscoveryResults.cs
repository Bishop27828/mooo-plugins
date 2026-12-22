using Jellyfin.Data.Enums;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Querying;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.Discovery;

public sealed class DiscoveryPayload
{
    public Guid UserId { get; set; }
    public string? AdditionalData { get; set; }
}

// Instantiated by Home Screen Sections through its dependency injection container.
public sealed class DiscoveryResults(
    ILibraryManager libraryManager,
    IUserManager userManager,
    IDtoService dtoService,
    ILogger<DiscoveryResults> logger)
{
    public QueryResult<BaseItemDto> GetResults(DiscoveryPayload payload)
    {
        var user = userManager.GetUserById(payload.UserId);
        if (user is null)
            return new QueryResult<BaseItemDto>();

        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        var allowedIds = new HashSet<Guid>();
        foreach (var id in config.IncludedLibraryIds ?? [])
            if (Guid.TryParse(id, out var parsed))
                allowedIds.Add(parsed);
        var restrictLibraries = (config.IncludedLibraryIds?.Length ?? 0) > 0;
        var dtoOptions = new DtoOptions
        {
            Fields = [ItemFields.PrimaryImageAspectRatio, ItemFields.Overview, ItemFields.Genres],
            ImageTypeLimit = 1,
            ImageTypes = [ImageType.Primary, ImageType.Thumb, ImageType.Backdrop],
            EnableImages = true
        };

        var folders = libraryManager.GetUserRootFolder().GetChildren(user, true)
            .OfType<Folder>().GroupBy(f => f.Id).ToDictionary(g => g.Key, g => g.First());
        var results = new List<BaseItemDto>();

        foreach (var library in libraryManager.GetVirtualFolders().OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (!Guid.TryParse(library.ItemId, out var folderId)
                || !folders.ContainsKey(folderId)
                || (restrictLibraries && !allowedIds.Contains(folderId)))
                continue;

            // Never fall back to the unrestricted root folder.
            var folder = libraryManager.GetItemById<Folder>(folderId, user);
            if (folder is null)
                continue;

            try
            {
                var collection = library.CollectionType?.ToString() ?? "mixed";
                BaseItem? selected;
                if (collection.Equals("music", StringComparison.OrdinalIgnoreCase))
                {
                    // Same underlying artist query and ancestor scope as Jellyfin's
                    // Artists endpoint: select artists, never individual tracks.
                    var artistQuery = new InternalItemsQuery(user)
                    {
                        AncestorIds = [folderId],
                        OrderBy = [(ItemSortBy.Random, SortOrder.Ascending)],
                        Limit = 1,
                        EnableTotalRecordCount = false,
                        DtoOptions = dtoOptions
                    };
                    selected = libraryManager.GetArtists(artistQuery).Items
                        .Select(x => x.Item).FirstOrDefault();
                }
                else
                {
                    var kinds = GetKinds(collection);
                    if (kinds.Length == 0)
                        continue;

                    var query = new InternalItemsQuery(user)
                    {
                        ParentId = folderId,
                        Recursive = true,
                        IncludeItemTypes = kinds,
                        IsMissing = false,
                        OrderBy = [(ItemSortBy.Random, SortOrder.Ascending)],
                        Limit = 1,
                        EnableTotalRecordCount = false,
                        DtoOptions = dtoOptions
                    };
                    if (config.UnwatchedOnly && kinds.All(x => x is BaseItemKind.Movie or BaseItemKind.Series))
                        query.IsPlayed = false;
                    selected = folder.GetItems(query).Items.FirstOrDefault();
                }

                if (selected is not null)
                {
                    var dto = dtoService.GetBaseItemDto(selected, dtoOptions, user);
                    // A response-only label for this particular recommendation. No media
                    // metadata is written, and native title and navigation stay unchanged.
                    dto.Taglines = [.. (dto.Taglines ?? []), LibraryLabelPrefix + (library.Name ?? collection)];
                    results.Add(dto);
                }
            }
            catch (Exception ex)
            {
                // One unsupported or temporarily unavailable library must not break Home.
                logger.LogWarning(ex, "Discovery could not query library {LibraryId}.", folderId);
            }
        }
        return new QueryResult<BaseItemDto>(results.ToArray());
    }

    internal const string LibraryLabelPrefix = "MoooDiscoveryLibrary:";

    internal static BaseItemKind[] GetKinds(string collection) => collection.ToLowerInvariant() switch
    {
        "movies" => [BaseItemKind.Movie],
        "tvshows" => [BaseItemKind.Series],
        "musicvideos" => [BaseItemKind.MusicVideo],
        "books" => [BaseItemKind.AudioBook, BaseItemKind.Book],
        "homevideos" => [BaseItemKind.Video, BaseItemKind.Movie],
        "mixed" or "folders" or "" => [BaseItemKind.Movie, BaseItemKind.Series],
        _ => []
    };
}
