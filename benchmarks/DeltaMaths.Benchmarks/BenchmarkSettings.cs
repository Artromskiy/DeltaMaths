using System.Globalization;

namespace Delta.Benchmarks;

internal static class BenchmarkSettings
{
    public const int DefaultCount = 256;

    public const int DefaultPointCount = 256;
    public const int DefaultSquareCount = 256;
    public static int Count { get; private set; } = ReadEnvironmentInt("DELTAMATHS_BENCHMARK_COUNT", DefaultCount);
    public static int PointCount { get; private set; } = ReadEnvironmentInt("DELTAMATHS_BENCHMARK_POINT_COUNT", DefaultPointCount);
    public static int SquareCount { get; private set; } = ReadEnvironmentInt("DELTAMATHS_BENCHMARK_SQUARE_COUNT", DefaultSquareCount);

    public static string[] Configure(string[] args)
    {
        var remaining = new List<string>(args.Length);
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] is "--point-count" or "--square-count"
                && i + 1 < args.Length
                && int.TryParse(args[i + 1], out var pairCount)
                && pairCount is >= 1 and <= 4096)
            {
                if (args[i] == "--point-count")
                {
                    PointCount = pairCount;
                }
                else
                {
                    SquareCount = pairCount;
                }

                i++;
                continue;
            }

            if (args[i] == "--count" && i + 1 < args.Length
                && int.TryParse(args[++i], out var count)
                && count is 256 or 4096 or 65536)
            {
                Count = count;
                continue;
            }

            remaining.Add(args[i]);
        }

        Environment.SetEnvironmentVariable("DELTAMATHS_BENCHMARK_COUNT", Count.ToString(CultureInfo.InvariantCulture));
        Environment.SetEnvironmentVariable("DELTAMATHS_BENCHMARK_POINT_COUNT", PointCount.ToString(CultureInfo.InvariantCulture));
        Environment.SetEnvironmentVariable("DELTAMATHS_BENCHMARK_SQUARE_COUNT", SquareCount.ToString(CultureInfo.InvariantCulture));

        return remaining.ToArray();
    }

    private static int ReadEnvironmentInt(string name, int fallback) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        ? value
        : fallback;
}
