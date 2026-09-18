using BenchmarkDotNet.Attributes;

namespace Delta.Benchmarks;

[MemoryDiagnoser]
public class SpanArrayIndexWriteBenchmarks
{
    public int BufferLength { get; set; } = BenchmarkSettings.SquareCount;

    private bool[] _arrayFirst = [];
    private bool[] _spanSecond = [];
    private bool[] _spanThird = [];
    private bool[] _arrayLast = [];

    [GlobalSetup]
    public void Setup()
    {
        _arrayFirst = new bool[BufferLength];
        _spanSecond = new bool[BufferLength];
        _spanThird = new bool[BufferLength];
        _arrayLast = new bool[BufferLength];
        SpanArrayAccessBenchmarkAssertions.ValidateOutputs(
            BufferLength,
            "The array and implicit Span outputs differ.",
            SpanAccessKernels.WriteArrayIndex(_arrayFirst),
            _arrayFirst,
            SpanAccessKernels.WriteImplicitSpanIndex(_spanSecond),
            _spanSecond,
            SpanAccessKernels.WriteImplicitSpanIndex(_spanThird),
            _spanThird,
            SpanAccessKernels.WriteArrayIndex(_arrayLast),
            _arrayLast);
    }

    [Benchmark(Baseline = true)]
    public int ArrayFirst() => SpanAccessKernels.WriteArrayIndex(_arrayFirst);

    [Benchmark]
    public int ImplicitSpanSecond() => SpanAccessKernels.WriteImplicitSpanIndex(_spanSecond);

    [Benchmark]
    public int ImplicitSpanThird() => SpanAccessKernels.WriteImplicitSpanIndex(_spanThird);

    [Benchmark]
    public int ArrayLast() => SpanAccessKernels.WriteArrayIndex(_arrayLast);

}

[MemoryDiagnoser]
public class SpanArrayRefWriteBenchmarks
{
    public int BufferLength { get; set; } = BenchmarkSettings.SquareCount;

    private bool[] _spanFirst = [];
    private bool[] _arrayRefSecond = [];
    private bool[] _arrayRefThird = [];
    private bool[] _spanLast = [];

    [GlobalSetup]
    public void Setup()
    {
        _spanFirst = new bool[BufferLength];
        _arrayRefSecond = new bool[BufferLength];
        _arrayRefThird = new bool[BufferLength];
        _spanLast = new bool[BufferLength];
        SpanArrayAccessBenchmarkAssertions.ValidateOutputs(
            BufferLength,
            "The implicit Span and ArrayAccess outputs differ.",
            SpanAccessKernels.WriteImplicitSpanRef(_spanFirst),
            _spanFirst,
            SpanAccessKernels.WriteArrayAccessRef(_arrayRefSecond),
            _arrayRefSecond,
            SpanAccessKernels.WriteArrayAccessRef(_arrayRefThird),
            _arrayRefThird,
            SpanAccessKernels.WriteImplicitSpanRef(_spanLast),
            _spanLast);
    }

    [Benchmark(Baseline = true)]
    public int ImplicitSpanRefFirst() => SpanAccessKernels.WriteImplicitSpanRef(_spanFirst);

    [Benchmark]
    public int ArrayAccessRefSecond() => SpanAccessKernels.WriteArrayAccessRef(_arrayRefSecond);

    [Benchmark]
    public int ArrayAccessRefThird() => SpanAccessKernels.WriteArrayAccessRef(_arrayRefThird);

    [Benchmark]
    public int ImplicitSpanRefLast() => SpanAccessKernels.WriteImplicitSpanRef(_spanLast);

}

internal static class SpanArrayAccessBenchmarkAssertions
{
    internal static void ValidateOutputs(
        int bufferLength,
        string errorMessage,
        int firstCount,
        bool[] first,
        int secondCount,
        bool[] second,
        int thirdCount,
        bool[] third,
        int lastCount,
        bool[] last)
    {
        int expectedCount = (bufferLength + 1) / 2;
        if (firstCount != expectedCount || secondCount != expectedCount
            || thirdCount != expectedCount || lastCount != expectedCount
            || !ResultsEqual(first, second) || !ResultsEqual(first, third) || !ResultsEqual(first, last))
        {
            throw new InvalidOperationException(errorMessage);
        }
    }

    private static bool ResultsEqual(ReadOnlySpan<bool> left, ReadOnlySpan<bool> right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (int i = 0; i < left.Length; i++)
        {
            if (left[i] != right[i])
            {
                return false;
            }
        }

        return true;
    }
}
