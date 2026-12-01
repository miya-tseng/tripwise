namespace TripWise.Application.Planning;

public static class PlannerLanguage
{
    public const string Chinese = "Traditional Chinese as used in Taiwan (繁體中文)";
    public const string English = "English";

    public static bool IsChinese(string text) =>
        text.Any(character => character is >= '一' and <= '鿿' or >= '㐀' and <= '䶿');

    public static string Of(string message, string? appLocale)
    {
        if (IsChinese(message))
        {
            return Chinese;
        }

        var letters = message.Where(char.IsLetter).ToList();

        if (letters.Count > 0 && letters.All(char.IsAscii))
        {
            return English;
        }

        if (letters.Count > 0)
        {
            return "the language of the traveller's latest message";
        }

        return appLocale is not null && appLocale.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? Chinese : English;
    }
}
