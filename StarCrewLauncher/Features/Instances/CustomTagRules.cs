namespace StarCrewLauncher.Features.Instances;

internal enum CustomTagIssue
{
    None,
    Empty,
    InvalidCharacters,
    TooLong,
    Duplicate,
    LimitReached,
}

internal readonly record struct CustomTagCheckResult(CustomTagIssue Issue, bool IsUnchanged)
{
    public bool CanSubmit => Issue == CustomTagIssue.None && !IsUnchanged;
}

internal static class CustomTagRules
{
    public const int MaxLength = 16;
    public const int MaxCount = 5;

    public static string Normalize(string? value) => value?.Trim() ?? string.Empty;

    public static CustomTagCheckResult Validate(
        string? value,
        IReadOnlyList<string> existingTags,
        string? currentTag = null
    )
    {
        ArgumentNullException.ThrowIfNull(existingTags);

        string tag = Normalize(value);
        if (tag.Length == 0)
        {
            return new CustomTagCheckResult(CustomTagIssue.Empty, false);
        }

        if (tag.Any(char.IsControl))
        {
            return new CustomTagCheckResult(CustomTagIssue.InvalidCharacters, false);
        }

        if (tag.Length > MaxLength)
        {
            return new CustomTagCheckResult(CustomTagIssue.TooLong, false);
        }

        if (currentTag is not null && string.Equals(tag, currentTag, StringComparison.Ordinal))
        {
            return new CustomTagCheckResult(CustomTagIssue.None, true);
        }

        if (existingTags.Contains(tag, StringComparer.Ordinal))
        {
            return new CustomTagCheckResult(CustomTagIssue.Duplicate, false);
        }

        if (currentTag is null && existingTags.Count >= MaxCount)
        {
            return new CustomTagCheckResult(CustomTagIssue.LimitReached, false);
        }

        return new CustomTagCheckResult(CustomTagIssue.None, false);
    }
}
