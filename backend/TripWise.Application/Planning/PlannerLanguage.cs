namespace TripWise.Application.Planning;

public static class PlannerLanguage
{
    public static bool IsChinese(string text) =>
        text.Any(character => character is >= '一' and <= '鿿' or >= '㐀' and <= '䶿');
}
