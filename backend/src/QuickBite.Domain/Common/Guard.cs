namespace QuickBite.Domain.Common;

/// <summary>
/// The last line of defence. The API has already checked the request and answered 400,
/// so if one of these throws, our own code has a bug and a 500 is the honest answer.
/// </summary>
internal static class Guard
{
    public static string Text(string value, int maxLength, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, name);
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"{name} can be at most {maxLength} characters.", name);
        return trimmed;
    }
}
