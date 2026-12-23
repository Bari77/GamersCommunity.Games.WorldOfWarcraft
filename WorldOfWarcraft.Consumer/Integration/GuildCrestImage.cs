using System.Globalization;
using WorldOfWarcraft.Database.Models;

namespace WorldOfWarcraft.Consumer.Integration;

/// <summary>
/// Address of the crest as one image, drawn on request by the WoW front (<c>crest-image/crest-image.mjs</c>).
/// It holds the whole crest, so nothing is stored and a changed crest gets another address.
/// </summary>
internal static class GuildCrestImage
{
    public static string Url(Guild guild, string assetsUrl, string? faction)
    {
        var side = string.Equals(faction, "horde", StringComparison.OrdinalIgnoreCase) ? "horde" : "alliance";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"{assetsUrl.TrimEnd('/')}/wow-crests/image/{side}-{guild.CrestEmblem:00}-{Hex(guild.CrestEmblemColor)}-{guild.CrestBorder:00}-{Hex(guild.CrestBorderColor)}-{Hex(guild.CrestBackgroundColor)}.svg");
    }

    private static string Hex(string color) => color.TrimStart('#').ToLowerInvariant();
}
