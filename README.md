# Mooo Plugins

Independent Jellyfin plugins maintained in the Bishop27828/mooo-plugins repository.

## Install from the catalogue

In Jellyfin Dashboard → Plugins → Repositories (Manage Repositories), add:

- Name: Mooo Plugins
- URL: `https://raw.githubusercontent.com/Bishop27828/mooo-plugins/main/manifest.json`

The URL becomes usable only once this repository is public and these files have been committed to its main branch.

### Jellyfin Discovery 1.0.0.0 (initial test release)

For Jellyfin Server / Web 12.4 (ABI 12.4.0.0). The plugin adds a **Discover Something New** homepage row via Home Screen Sections. Select one random title per supported, accessible library: whole films, whole TV series, or music artists — not random episodes or songs.

Before installing Discovery, add the dependency repository:

`https://www.iamparadox.dev/jellyfin/plugins/manifest.json`

Install File Transformation, Plugin Pages and Home Screen Sections builds compatible with 12.4 and restart Jellyfin. Then install Jellyfin Discovery from the Mooo Plugins catalogue and restart again.

In Modular Home, enable Discover Something New and retain the normal sections you wish to display. A registration task named Register Jellyfin Discovery is available under scheduled tasks if necessary. The plugin relies on HSS for display; native TV apps may not support the row.

## Validation

The release DLL was built against the Jellyfin 12.4.0 NuGet packages, with no warnings or errors. Standalone registration smoke tests passed; live Jellyfin integration is not yet verified. Use this initial release for testing. The plugin does not provide a manual shuffle button or standalone admin settings page at present.

## Source, rebuild and tests

Requires .NET 10 SDK.

```sh
dotnet build src/Jellyfin.Plugin.Discovery -c Release
dotnet run --project tests/RegistrationSmoke -c Release
```

The versioned install ZIP contains only the plugin DLL at its root. The manifest checksum is an MD5 checksum of the ZIP as required by Jellyfin; SHA256SUMS is also provided for independent integrity checking. For a future release, use a new versioned ZIP and update the manifest with that file's URL, matching checksum, version and target ABI; retain old packages if rollback is desired.

## License

GPL-3.0-only. See LICENSE.

## Dependencies

- [Home Screen Sections](https://github.com/IAmParadox27/jellyfin-plugin-home-sections)
- [File Transformation](https://github.com/IAmParadox27/jellyfin-plugin-file-transformation)
- [Plugin Pages](https://github.com/IAmParadox27/jellyfin-plugin-pages)

## Version 1.0.1.0 — library labels

The Discovery homepage row now includes the exact library name above each thumbnail. It preserves normal item titles and links and works with custom library names. The original recommendation logic and stable plugin/section IDs are unchanged.

Install the update from the existing Mooo Plugins catalogue and fully stop/start Jellyfin, then hard-refresh the web client. The additional scheduled task **Register Discovery Library Labels** registers a small client asset using File Transformation; if the labels do not appear, run this task and reload with browser cache disabled. The labels target the Jellyfin web homepage only, not the HSS admin preview or native TV apps.

The new release compiles successfully against Jellyfin 12.4.0. Existing registration/type-mapping smoke tests, index transformation tests and a simulated DOM label-rendering test passed. Live rendering on an actual Jellyfin server is not yet verified.

For local DOM tests, install jsdom 26.1.0 in an isolated Node environment and run:
```sh
node tests/LabelSmoke/label-smoke.cjs
```
