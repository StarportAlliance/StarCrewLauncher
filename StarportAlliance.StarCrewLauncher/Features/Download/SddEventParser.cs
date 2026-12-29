using System.Text.Json;

namespace StarportAlliance.StarCrewLauncher.Features.Download;

internal sealed record SddEvent(string Name, JsonElement Payload);

internal static class SddEventParser
{
    public static List<SddEvent> ParseEvents(IReadOnlyList<string> lines)
    {
        List<SddEvent> events = [];
        foreach (string line in lines)
        {
            if (TryParseEvent(line) is { } item)
            {
                events.Add(item);
            }
        }

        return events;
    }

    public static SddEvent? TryParseEvent(string line)
    {
        if (line.Length == 0 || line[0] != '{')
        {
            return null;
        }

        try
        {
            using JsonDocument document = JsonDocument.Parse(line);
            JsonElement root = document.RootElement;
            if (
                root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("event", out JsonElement nameElement)
                || nameElement.ValueKind != JsonValueKind.String
                || nameElement.GetString() is not { } name
            )
            {
                return null;
            }

            return new SddEvent(name, root.Clone());
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
