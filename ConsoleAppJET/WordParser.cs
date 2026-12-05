namespace ConsoleAppJET;

public static class WordParser
{
    public static List<(string English, string Japanese)> Parse(TextReader reader)
    {
        var result = new List<(string English, string Japanese)>();

        string? line;
        while ((line = reader.ReadLine()) != null)
        {
            var entry = ParseLine(line);
            if (entry != null)
                result.Add(entry.Value);
        }

        return result;
    }

    public static async Task<List<(string English, string Japanese)>> ParseAsync(TextReader reader)
    {
        var result = new List<(string English, string Japanese)>();

        string? line;
        while ((line = await reader.ReadLineAsync()) != null)
        {
            var entry = ParseLine(line);
            if (entry != null)
                result.Add(entry.Value);
        }

        return result;
    }

    private static (string English, string Japanese)? ParseLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return null;

        string[] parts = line.Split(',');

        if (parts.Length != 2)
            return null;

        string english = parts[0].Trim();
        string japanese = parts[1].Trim();

        if (english.Length == 0 || japanese.Length == 0)
            return null;

        return (english, japanese);
    }
}
