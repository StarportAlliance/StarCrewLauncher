using StarCrewLauncher.Features.Instances;

namespace StarCrewLauncher.Tests;

internal sealed class CustomTagRulesTests
{
    [Test]
    [Arguments("  主力  ", CustomTagIssue.None)]
    [Arguments("   ", CustomTagIssue.Empty)]
    [Arguments("甲\n乙", CustomTagIssue.InvalidCharacters)]
    public async Task ValidateTrimsWhitespaceAndRejectsBlankOrControlCharacters(
        string input,
        CustomTagIssue expectedIssue
    )
    {
        CustomTagCheckResult result = CustomTagRules.Validate(input, []);
        await Assert.That(result.Issue).IsEqualTo(expectedIssue);
        await Assert.That(result.CanSubmit).IsEqualTo(expectedIssue == CustomTagIssue.None);
    }

    [Test]
    [Arguments(10, CustomTagIssue.None)]
    [Arguments(11, CustomTagIssue.TooLong)]
    public async Task ValidateChecksTagLengthBoundary(int length, CustomTagIssue expectedIssue)
    {
        string input = "  " + new string('标', length) + "  ";
        CustomTagCheckResult result = CustomTagRules.Validate(input, []);
        await Assert.That(result.Issue).IsEqualTo(expectedIssue);
        await Assert.That(result.CanSubmit).IsEqualTo(expectedIssue == CustomTagIssue.None);
    }

    [Test]
    [Arguments("Mod", null, CustomTagIssue.Duplicate, false, false)]
    [Arguments("mod", null, CustomTagIssue.None, false, true)]
    [Arguments(" Mod ", "Mod", CustomTagIssue.None, true, false)]
    [Arguments("mod", "Mod", CustomTagIssue.None, false, true)]
    public async Task ValidateDuplicateIsCaseSensitiveAndHandlesSelfEdit(
        string input,
        string? currentTag,
        CustomTagIssue expectedIssue,
        bool expectedIsUnchanged,
        bool expectedCanSubmit
    )
    {
        string[] existing = ["Mod", "常用"];
        CustomTagCheckResult result = CustomTagRules.Validate(input, existing, currentTag);
        await Assert.That(result.Issue).IsEqualTo(expectedIssue);
        await Assert.That(result.IsUnchanged).IsEqualTo(expectedIsUnchanged);
        await Assert.That(result.CanSubmit).IsEqualTo(expectedCanSubmit);
    }

    [Test]
    [Arguments("6", null, CustomTagIssue.LimitReached, false)]
    [Arguments("改名", "1", CustomTagIssue.None, true)]
    public async Task ValidateLimitOnlyBlocksNewTagsBeyondFive(
        string input,
        string? currentTag,
        CustomTagIssue expectedIssue,
        bool expectedCanSubmit
    )
    {
        string[] full = ["1", "2", "3", "4", "5"];
        CustomTagCheckResult result = CustomTagRules.Validate(input, full, currentTag);
        await Assert.That(result.Issue).IsEqualTo(expectedIssue);
        await Assert.That(result.CanSubmit).IsEqualTo(expectedCanSubmit);
    }
}
