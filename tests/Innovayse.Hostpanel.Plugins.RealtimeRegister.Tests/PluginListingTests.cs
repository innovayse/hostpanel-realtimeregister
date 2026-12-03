using System.Text.RegularExpressions;
using Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.RealtimeRegister.Tests;

/// <summary>
/// What the marketplace shows for the plugin from <c>plugin.json</c>: the tags. The marketplace refuses a package whose
/// tags break its rules, so this test fails first, in this repository, instead of at publish time.
/// </summary>
public sealed partial class PluginListingTests
{
    /// <summary>The most tags a manifest may list.</summary>
    private const int MaxTags = 10;

    /// <summary>A tag: 2 to 30 lowercase letters, digits or hyphens.</summary>
    /// <returns>The pattern.</returns>
    [GeneratedRegex("^[a-z0-9-]{2,30}$", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();

    /// <summary>The manifest lists one to ten tags, each well formed, none twice.</summary>
    [Fact]
    public void Manifest_ListsWellFormedTags()
    {
        using var manifest = RepositoryFiles.ReadManifest();
        var tags = manifest.RootElement.GetProperty("tags")
            .EnumerateArray()
            .Select(tag => tag.GetString() ?? string.Empty)
            .ToList();

        Assert.NotEmpty(tags);
        Assert.True(tags.Count <= MaxTags, "A manifest lists at most 10 tags.");
        Assert.Equal(tags.Count, tags.Distinct().Count());
        Assert.All(tags, tag => Assert.Matches(TagPattern(), tag));
    }
}
