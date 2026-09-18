using BenchmarkDotNet.Attributes;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Delta.Benchmarks;

[MemoryDiagnoser]
public class PointSquareNeighborBenchmarks
{
    private const float WorldHalfExtent = 1000f;
    private static readonly bool CanUseVecTVectorOperations = Vector.IsHardwareAccelerated;

    public int PointCount { get; set; } = BenchmarkSettings.PointCount;
    public int SquareCount { get; set; } = BenchmarkSettings.SquareCount;

    private float[] _pointX = [];
    private float[] _pointY = [];
    private float[] _squareX = [];
    private float[] _squareY = [];
    private float[] _squareWidth = [];
    private float[] _squareHeight = [];
    private float2VecT[] _vecTPoints = [];
    private float4VecT[] _vecTSquares = [];
    private bool[] _scalarResults = [];
    private bool[] _vecTResults = [];

    [GlobalSetup]
    public void Setup()
    {
        ValidateVecTOperations();
        Console.WriteLine(
            $"PointSquare workload: points={PointCount}, squares={SquareCount}; VecT SIMD={CanUseVecTVectorOperations}, Vector<float>.Count={Vector<float>.Count}");

        _pointX = new float[PointCount];
        _pointY = new float[PointCount];
        _squareX = new float[SquareCount];
        _squareY = new float[SquareCount];
        _squareWidth = new float[SquareCount];
        _squareHeight = new float[SquareCount];
        _vecTPoints = new float2VecT[PointCount];
        _vecTSquares = new float4VecT[SquareCount];
        _scalarResults = new bool[SquareCount];
        _vecTResults = new bool[SquareCount];

        var random = new DeterministicRandom(0x51A7);
        for (int i = 0; i < PointCount; i++)
        {
            float x = random.NextSingle() * (WorldHalfExtent * 2f) - WorldHalfExtent;
            float y = random.NextSingle() * (WorldHalfExtent * 2f) - WorldHalfExtent;
            _pointX[i] = x;
            _pointY[i] = y;
            _vecTPoints[i] = new float2VecT(x, y);
        }

        for (int i = 0; i < SquareCount; i++)
        {
            float x = random.NextSingle() * (WorldHalfExtent * 2f) - WorldHalfExtent;
            float y = random.NextSingle() * (WorldHalfExtent * 2f) - WorldHalfExtent;
            float width = 10f + random.NextSingle() * 90f;
            float height = 10f + random.NextSingle() * 90f;
            _squareX[i] = x;
            _squareY[i] = y;
            _squareWidth[i] = width;
            _squareHeight[i] = height;
            _vecTSquares[i] = new float4VecT(x, y, width, height);
        }

        int scalarCount = FindScalar(_scalarResults);
        int vecTCount = FindVecT(_vecTResults);
        if (scalarCount != vecTCount || !ResultsEqual(_scalarResults, _vecTResults))
        {
            throw new InvalidOperationException("The VecT result differs from the scalar result.");
        }
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("PointSquare.NxM")]
    public int Scalar() => FindScalar(_scalarResults);

    [Benchmark]
    [BenchmarkCategory("PointSquare.NxM")]
    public int VecT() => FindVecT(_vecTResults);

    private int FindScalar(Span<bool> containsPoint)
    {
        int count = 0;
        for (int squareIndex = 0; squareIndex < _squareX.Length; squareIndex++)
        {
            float halfWidth = _squareWidth[squareIndex] * 0.5f;
            float halfHeight = _squareHeight[squareIndex] * 0.5f;
            float minimumX = _squareX[squareIndex] - halfWidth;
            float maximumX = _squareX[squareIndex] + halfWidth;
            float minimumY = _squareY[squareIndex] - halfHeight;
            float maximumY = _squareY[squareIndex] + halfHeight;
            bool found = false;
            for (int pointIndex = 0; pointIndex < _pointX.Length; pointIndex++)
            {
                if (_pointX[pointIndex] >= minimumX && _pointX[pointIndex] <= maximumX
                    && _pointY[pointIndex] >= minimumY && _pointY[pointIndex] <= maximumY)
                {
                    found = true;
                    break;
                }
            }

            containsPoint[squareIndex] = found;
            count += found ? 1 : 0;
        }

        return count;
    }

    private int FindVecT(Span<bool> containsPoint)
    {
        if (!CanUseVecTVectorOperations)
        {
            return FindScalar(containsPoint);
        }

        int count = 0;
        ref float2VecT firstPoint = ref MemoryMarshal.GetArrayDataReference(_vecTPoints);
        for (int squareIndex = 0; squareIndex < _vecTSquares.Length; squareIndex++)
        {
            var square = _vecTSquares[squareIndex];
            var position = square.XY;
            var halfSize = square.ZW * 0.5f;
            var minimum = position - halfSize;
            var maximum = position + halfSize;
            bool found = false;
            for (int pointIndex = 0; pointIndex < _vecTPoints.Length; pointIndex++)
            {
                ref float2VecT point = ref Unsafe.Add(ref firstPoint, pointIndex);
                if (bool2VecT.All(float2VecT.WithinInclusive(in point, in minimum, in maximum)))
                {
                    found = true;
                    break;
                }
            }

            containsPoint[squareIndex] = found;
            count += found ? 1 : 0;
        }

        return count;
    }

    private static void ValidateVecTOperations()
    {
        if (Unsafe.SizeOf<bool>() != sizeof(byte)
            || Unsafe.SizeOf<float2VecT>() != 2 * sizeof(float)
            || Unsafe.SizeOf<float4VecT>() != 4 * sizeof(float)
            || Unsafe.SizeOf<bool2VecT>() != 2 * sizeof(bool))
        {
            throw new InvalidOperationException("A VecT type no longer matches its scalar component layout.");
        }

        var expected2 = new float2VecT(8f, 24f);
        var actual2 = (new float2VecT(2f, 6f) + new float2VecT(3f, 9f) - new float2VecT(1f, 3f)) * 2f;
        if (!bool2VecT.All((actual2 >= expected2) & (actual2 <= expected2)))
        {
            throw new InvalidOperationException("The VecT float2/bool2 operators differ from scalar arithmetic.");
        }

        var minimum = new float2VecT(-1f, -2f);
        var maximum = new float2VecT(3f, 4f);
        if (!bool2VecT.All(float2VecT.WithinInclusive(new float2VecT(1f, 2f), minimum, maximum))
            || bool2VecT.All(float2VecT.WithinInclusive(new float2VecT(-2f, 2f), minimum, maximum))
            || bool2VecT.All(float2VecT.WithinInclusive(new float2VecT(1f, 5f), minimum, maximum)))
        {
            throw new InvalidOperationException("The VecT float2 inclusive comparison differs from scalar comparisons.");
        }

        if (Vector<float>.Count == 4
            && (!bool2VecT.All(float2VecT.WithinInclusiveFourLane(new float2VecT(1f, 2f), minimum, maximum))
                || bool2VecT.All(float2VecT.WithinInclusiveFourLane(new float2VecT(-2f, 2f), minimum, maximum))
                || bool2VecT.All(float2VecT.WithinInclusiveFourLane(new float2VecT(1f, 5f), minimum, maximum))))
        {
            throw new InvalidOperationException("The four-lane VecT float2 inclusive comparison differs from scalar comparisons.");
        }

        var expected4 = new float4VecT(4f, 8f, 12f, 16f);
        var actual4 = (new float4VecT(1f, 2f, 3f, 4f) + new float4VecT(3f, 4f, 5f, 6f)
            - new float4VecT(2f, 2f, 2f, 2f)) * 2f;
        if (!bool2VecT.All((actual4.XY >= expected4.XY) & (actual4.XY <= expected4.XY))
            || !bool2VecT.All((actual4.ZW >= expected4.ZW) & (actual4.ZW <= expected4.ZW)))
        {
            throw new InvalidOperationException("The VecT float4 operators differ from scalar arithmetic.");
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

    [StructLayout(LayoutKind.Sequential)]
    private struct float2VecT
    {
        private float _x;
        private float _y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float2VecT(float x, float y)
        {
            _x = x;
            _y = y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2VecT operator +(float2VecT left, float2VecT right)
        {
            int vectorLaneCount = Vector<float>.Count;
            if (Vector.IsHardwareAccelerated && vectorLaneCount == 4)
            {
                return FromFourLaneVector(Vector.Add(AsFourLaneVector(left), AsFourLaneVector(right)));
            }

            if (Vector.IsHardwareAccelerated && vectorLaneCount <= 2 && 2 % vectorLaneCount == 0)
            {
                float2VecT result = default;
                ref Vector<float> leftVectors = ref Unsafe.As<float2VecT, Vector<float>>(ref left);
                ref Vector<float> rightVectors = ref Unsafe.As<float2VecT, Vector<float>>(ref right);
                ref Vector<float> resultVectors = ref Unsafe.As<float2VecT, Vector<float>>(ref result);
                int vectorCount = 2 / vectorLaneCount;
                for (int vectorIndex = 0; vectorIndex < vectorCount; vectorIndex++)
                {
                    Unsafe.Add(ref resultVectors, vectorIndex) = Vector.Add(
                        Unsafe.Add(ref leftVectors, vectorIndex), Unsafe.Add(ref rightVectors, vectorIndex));
                }

                return result;
            }

            return new(left._x + right._x, left._y + right._y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2VecT operator -(float2VecT left, float2VecT right)
        {
            int vectorLaneCount = Vector<float>.Count;
            if (Vector.IsHardwareAccelerated && vectorLaneCount == 4)
            {
                return FromFourLaneVector(Vector.Subtract(AsFourLaneVector(left), AsFourLaneVector(right)));
            }

            if (Vector.IsHardwareAccelerated && vectorLaneCount <= 2 && 2 % vectorLaneCount == 0)
            {
                float2VecT result = default;
                ref Vector<float> leftVectors = ref Unsafe.As<float2VecT, Vector<float>>(ref left);
                ref Vector<float> rightVectors = ref Unsafe.As<float2VecT, Vector<float>>(ref right);
                ref Vector<float> resultVectors = ref Unsafe.As<float2VecT, Vector<float>>(ref result);
                int vectorCount = 2 / vectorLaneCount;
                for (int vectorIndex = 0; vectorIndex < vectorCount; vectorIndex++)
                {
                    Unsafe.Add(ref resultVectors, vectorIndex) = Vector.Subtract(
                        Unsafe.Add(ref leftVectors, vectorIndex), Unsafe.Add(ref rightVectors, vectorIndex));
                }

                return result;
            }

            return new(left._x - right._x, left._y - right._y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float2VecT operator *(float2VecT value, float scalar)
        {
            int vectorLaneCount = Vector<float>.Count;
            if (Vector.IsHardwareAccelerated && vectorLaneCount == 4)
            {
                return FromFourLaneVector(Vector.Multiply(AsFourLaneVector(value), new Vector<float>(scalar)));
            }

            if (Vector.IsHardwareAccelerated && vectorLaneCount <= 2 && 2 % vectorLaneCount == 0)
            {
                float2VecT result = default;
                ref Vector<float> valueVectors = ref Unsafe.As<float2VecT, Vector<float>>(ref value);
                ref Vector<float> resultVectors = ref Unsafe.As<float2VecT, Vector<float>>(ref result);
                Vector<float> scalarVector = new(scalar);
                int vectorCount = 2 / vectorLaneCount;
                for (int vectorIndex = 0; vectorIndex < vectorCount; vectorIndex++)
                {
                    Unsafe.Add(ref resultVectors, vectorIndex) = Vector.Multiply(
                        Unsafe.Add(ref valueVectors, vectorIndex), scalarVector);
                }

                return result;
            }

            return new(value._x * scalar, value._y * scalar);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2VecT operator >=(float2VecT left, float2VecT right) =>
            CompareGreaterThanOrEqual(left, right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2VecT operator <=(float2VecT left, float2VecT right) =>
            CompareLessThanOrEqual(left, right);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2VecT WithinInclusive(
            in float2VecT value,
            in float2VecT minimum,
            in float2VecT maximum)
        {
            if (Vector.IsHardwareAccelerated && Vector<float>.Count is 2 or 4)
            {
                Vector<float> valueVector = Vector<float>.Count == 2
                    ? Unsafe.As<float2VecT, Vector<float>>(ref Unsafe.AsRef(in value))
                    : AsFourLaneVector(in value);
                Vector<float> minimumVector = Vector<float>.Count == 2
                    ? Unsafe.As<float2VecT, Vector<float>>(ref Unsafe.AsRef(in minimum))
                    : AsFourLaneVector(in minimum);
                Vector<float> maximumVector = Vector<float>.Count == 2
                    ? Unsafe.As<float2VecT, Vector<float>>(ref Unsafe.AsRef(in maximum))
                    : AsFourLaneVector(in maximum);
                Vector<int> lower = Vector.GreaterThanOrEqual(valueVector, minimumVector);
                Vector<int> upper = Vector.LessThanOrEqual(valueVector, maximumVector);
                Vector<int> within = Vector.BitwiseAnd(lower, upper);
                return ToBool2(within);
            }

            return new(
                (value._x >= minimum._x) & (value._x <= maximum._x),
                (value._y >= minimum._y) & (value._y <= maximum._y));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector<float> AsFourLaneVector(in float2VecT value)
        {
            // The upper lanes are unspecified; float2 operations observe only the low two lanes.
            Vector128<float> vector128 = Vector128.CreateScalarUnsafe(value._x).WithElement(1, value._y);
            return Unsafe.As<Vector128<float>, Vector<float>>(ref vector128);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float2VecT FromFourLaneVector(Vector<float> value)
        {
            Vector128<float> vector128 = Unsafe.As<Vector<float>, Vector128<float>>(ref value);
            return new(vector128.GetElement(0), vector128.GetElement(1));
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool2VecT ToBool2(Vector<int> mask)
        {
            if (Vector<int>.Count == 4)
            {
                Vector128<int> vector128 = Unsafe.As<Vector<int>, Vector128<int>>(ref mask);
                return new(vector128.GetElement(0) != 0, vector128.GetElement(1) != 0);
            }

            return new(mask[0] != 0, mask[1] != 0);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2VecT WithinInclusiveFourLane(float2VecT value, float2VecT minimum, float2VecT maximum)
        {
            Vector<float> valueVector = AsFourLaneVector(in value);
            Vector<float> minimumVector = AsFourLaneVector(in minimum);
            Vector<float> maximumVector = AsFourLaneVector(in maximum);
            Vector<int> lower = Vector.GreaterThanOrEqual(valueVector, minimumVector);
            Vector<int> upper = Vector.LessThanOrEqual(valueVector, maximumVector);
            Vector<int> within = Vector.BitwiseAnd(lower, upper);
            return ToBool2(within);
        }

        public float X
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _x;
        }

        public float Y
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => _y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool2VecT CompareGreaterThanOrEqual(float2VecT left, float2VecT right)
        {
            if (Vector.IsHardwareAccelerated && Vector<float>.Count == 2)
            {
                Vector<int> mask = Vector.GreaterThanOrEqual(
                    Unsafe.As<float2VecT, Vector<float>>(ref left),
                    Unsafe.As<float2VecT, Vector<float>>(ref right));
                return ToBool2(mask);
            }

            if (Vector.IsHardwareAccelerated && Vector<float>.Count == 4)
            {
                Vector<int> mask = Vector.GreaterThanOrEqual(AsFourLaneVector(in left), AsFourLaneVector(in right));
                return ToBool2(mask);
            }

            return new(left._x >= right._x, left._y >= right._y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool2VecT CompareLessThanOrEqual(float2VecT left, float2VecT right)
        {
            if (Vector.IsHardwareAccelerated && Vector<float>.Count == 2)
            {
                Vector<int> mask = Vector.LessThanOrEqual(
                    Unsafe.As<float2VecT, Vector<float>>(ref left),
                    Unsafe.As<float2VecT, Vector<float>>(ref right));
                return ToBool2(mask);
            }

            if (Vector.IsHardwareAccelerated && Vector<float>.Count == 4)
            {
                Vector<int> mask = Vector.LessThanOrEqual(AsFourLaneVector(in left), AsFourLaneVector(in right));
                return ToBool2(mask);
            }

            return new(left._x <= right._x, left._y <= right._y);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct float4VecT
    {
        private float _x;
        private float _y;
        private float _z;
        private float _w;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float4VecT(float x, float y, float z, float w)
        {
            _x = x;
            _y = y;
            _z = z;
            _w = w;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4VecT operator +(float4VecT left, float4VecT right)
        {
            int vectorLaneCount = Vector<float>.Count;
            if (Vector.IsHardwareAccelerated && vectorLaneCount <= 4 && 4 % vectorLaneCount == 0)
            {
                float4VecT result = default;
                ref Vector<float> leftVectors = ref Unsafe.As<float4VecT, Vector<float>>(ref left);
                ref Vector<float> rightVectors = ref Unsafe.As<float4VecT, Vector<float>>(ref right);
                ref Vector<float> resultVectors = ref Unsafe.As<float4VecT, Vector<float>>(ref result);
                int vectorCount = 4 / vectorLaneCount;
                for (int vectorIndex = 0; vectorIndex < vectorCount; vectorIndex++)
                {
                    Unsafe.Add(ref resultVectors, vectorIndex) = Vector.Add(
                        Unsafe.Add(ref leftVectors, vectorIndex), Unsafe.Add(ref rightVectors, vectorIndex));
                }

                return result;
            }

            return new(left._x + right._x, left._y + right._y, left._z + right._z, left._w + right._w);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4VecT operator -(float4VecT left, float4VecT right)
        {
            int vectorLaneCount = Vector<float>.Count;
            if (Vector.IsHardwareAccelerated && vectorLaneCount <= 4 && 4 % vectorLaneCount == 0)
            {
                float4VecT result = default;
                ref Vector<float> leftVectors = ref Unsafe.As<float4VecT, Vector<float>>(ref left);
                ref Vector<float> rightVectors = ref Unsafe.As<float4VecT, Vector<float>>(ref right);
                ref Vector<float> resultVectors = ref Unsafe.As<float4VecT, Vector<float>>(ref result);
                int vectorCount = 4 / vectorLaneCount;
                for (int vectorIndex = 0; vectorIndex < vectorCount; vectorIndex++)
                {
                    Unsafe.Add(ref resultVectors, vectorIndex) = Vector.Subtract(
                        Unsafe.Add(ref leftVectors, vectorIndex), Unsafe.Add(ref rightVectors, vectorIndex));
                }

                return result;
            }

            return new(left._x - right._x, left._y - right._y, left._z - right._z, left._w - right._w);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static float4VecT operator *(float4VecT value, float scalar)
        {
            int vectorLaneCount = Vector<float>.Count;
            if (Vector.IsHardwareAccelerated && vectorLaneCount <= 4 && 4 % vectorLaneCount == 0)
            {
                float4VecT result = default;
                ref Vector<float> valueVectors = ref Unsafe.As<float4VecT, Vector<float>>(ref value);
                ref Vector<float> resultVectors = ref Unsafe.As<float4VecT, Vector<float>>(ref result);
                Vector<float> scalarVector = new(scalar);
                int vectorCount = 4 / vectorLaneCount;
                for (int vectorIndex = 0; vectorIndex < vectorCount; vectorIndex++)
                {
                    Unsafe.Add(ref resultVectors, vectorIndex) = Vector.Multiply(
                        Unsafe.Add(ref valueVectors, vectorIndex), scalarVector);
                }

                return result;
            }

            return new(value._x * scalar, value._y * scalar, value._z * scalar, value._w * scalar);
        }

        public float2VecT XY
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Unsafe.As<float4VecT, float2VecT>(ref Unsafe.AsRef(in this));
        }

        public float2VecT ZW
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => Unsafe.Add(ref Unsafe.As<float4VecT, float2VecT>(ref Unsafe.AsRef(in this)), 1);
        }

    }

    [StructLayout(LayoutKind.Sequential)]
    private struct bool2VecT
    {
        private bool _x;
        private bool _y;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool2VecT(bool x, bool y)
        {
            _x = x;
            _y = y;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool2VecT operator &(bool2VecT left, bool2VecT right)
        {
            return new(left._x & right._x, left._y & right._y);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool All(bool2VecT value) => value._x & value._y;

    }
}
