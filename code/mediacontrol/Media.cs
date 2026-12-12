using System;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Sandbox;

namespace Cinema;

public enum MediaKind
{
    YouTube,
    /// <summary>A direct video file URL, played with <see cref="VideoPlayer"/>.</summary>
    Direct,
}

/// <summary>
/// One entry in a theater's queue. A plain serializable class: the controller replicates it as JSON
/// inside a <c>[Sync] string</c>, which keeps networking independent of custom type support.
/// </summary>
public class Media
{
    public int Id { get; set; }
    public MediaKind Kind { get; set; }
    /// <summary>YouTube video id, or the direct URL.</summary>
    public string Source { get; set; }
    public string Title { get; set; }
    public string Thumbnail { get; set; }
    /// <summary>Seconds. 0 = unknown (a direct video reports it once loaded).</summary>
    public float Duration { get; set; }
    public string RequestorName { get; set; }
    public Guid RequestorId { get; set; }
    public int Score { get; set; }
    public int Likes { get; set; }
    public int Dislikes { get; set; }

    [JsonIgnore]
    public string DurationFormatted => Duration <= 0 ? "--:--" : TimeSpan.FromSeconds(Duration).ToString(Duration >= 3600 ? @"h\:mm\:ss" : @"m\:ss");

    public static readonly string ApiUrl = "https://cinema-api.fly.dev";
    public const float DefaultDuration = 300;

    private class ParseApiResponse
    {
        [JsonPropertyName("durationInSeconds")] public int DurationInSeconds { get; set; }
        [JsonPropertyName("title")] public string Title { get; set; }
        [JsonPropertyName("thumbnail")] public string Thumbnail { get; set; }
        [JsonPropertyName("canEmbed")] public bool CanEmbed { get; set; }
    }

    private class OEmbedResponse
    {
        [JsonPropertyName("title")] public string Title { get; set; }
        [JsonPropertyName("thumbnail_url")] public string Thumbnail { get; set; }
    }

    /// <summary>
    /// Extracts a YouTube id from an id, youtu.be link or youtube.com link. Returns null if
    /// the input is not a YouTube reference.
    /// </summary>
    public static string ParseYouTubeId(string input)
    {
        input = input?.Trim();
        if (string.IsNullOrEmpty(input)) return null;

        if (input.Length == 11 && IsIdChars(input)) return input;

        if (input.StartsWith("youtu") || input.StartsWith("www.youtu") || input.StartsWith("m.youtu"))
            input = "https://" + input;

        if (!Uri.TryCreate(input, UriKind.Absolute, out var uri)) return null;
        if (uri.Host.Contains("youtu.be"))
        {
            var id = uri.AbsolutePath.Trim('/');
            return id.Length == 11 && IsIdChars(id) ? id : null;
        }
        if (!uri.Host.Contains("youtube")) return null;

        foreach (var pair in uri.Query.TrimStart('?').Split('&'))
        {
            var kv = pair.Split('=', 2);
            if (kv.Length == 2 && kv[0] == "v" && kv[1].Length == 11 && IsIdChars(kv[1])) return kv[1];
        }

        // /embed/ID and /shorts/ID
        var parts = uri.AbsolutePath.Trim('/').Split('/');
        if (parts.Length == 2 && (parts[0] == "embed" || parts[0] == "shorts") && parts[1].Length == 11 && IsIdChars(parts[1]))
            return parts[1];

        return null;
    }

    private static bool IsIdChars(string s)
    {
        foreach (var c in s)
            if (!(char.IsLetterOrDigit(c) || c == '-' || c == '_')) return false;
        return true;
    }

    public static bool IsDirectUrl(string input, out string url)
    {
        url = input?.Trim();
        return url is { Length: > 8 and < 400 }
            && Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    /// <summary>Host only. Builds a queue entry from user input, or null if it is not playable.</summary>
    public static async Task<Media> Create(string input, Connection requestor, int id)
    {
        var media = new Media
        {
            Id = id,
            RequestorName = requestor?.DisplayName ?? "Unknown",
            RequestorId = requestor?.Id ?? Guid.Empty,
        };

        var yt = ParseYouTubeId(input);
        if (yt != null)
        {
            media.Kind = MediaKind.YouTube;
            media.Source = yt;
            media.Title = "YouTube " + yt;
            media.Duration = DefaultDuration;
            media.Thumbnail = $"https://i.ytimg.com/vi/{yt}/hqdefault.jpg";

            try
            {
                var o = await Http.RequestJsonAsync<OEmbedResponse>($"https://www.youtube.com/oembed?format=json&url=https://www.youtube.com/watch?v={yt}", "GET");
                if (!string.IsNullOrWhiteSpace(o?.Title)) media.Title = o.Title;
            }
            catch (Exception e) { Log.Warning($"oEmbed lookup failed: {e.Message}"); }

            try
            {
                var p = await Http.RequestJsonAsync<ParseApiResponse>($"{ApiUrl}/api/parse2?type=yt&id={yt}", "GET");
                if (p != null && p.DurationInSeconds > 0) media.Duration = p.DurationInSeconds;
                if (!string.IsNullOrWhiteSpace(p?.Title)) media.Title = p.Title;
            }
            catch (Exception e) { Log.Warning($"Duration lookup failed (using {DefaultDuration}s, vote-skip to move on): {e.Message}"); }

            return media;
        }

        if (IsDirectUrl(input, out var url))
        {
            media.Kind = MediaKind.Direct;
            media.Source = url;
            var path = new Uri(url).AbsolutePath;
            media.Title = System.IO.Path.GetFileName(path);
            if (string.IsNullOrEmpty(media.Title)) media.Title = url;
            media.Duration = 0;
            return media;
        }

        return null;
    }
}
