using System;
using System.Runtime.CompilerServices;

namespace Delta.Benchmarks
{
    public static class SpanAccessKernels
    {
        public static int WriteArrayIndex(bool[] values)
        {
            int count = 0;
            for (int i = 0; i < values.Length; i++)
            {
                bool value = (i & 1) == 0;
                values[i] = value;
                count += value ? 1 : 0;
            }

            return count;
        }

        public static int WriteImplicitSpanIndex(bool[] values)
        {
            Span<bool> span = values;
            int count = 0;
            for (int i = 0; i < span.Length; i++)
            {
                bool value = (i & 1) == 0;
                span[i] = value;
                count += value ? 1 : 0;
            }

            return count;
        }

        public static int WriteImplicitSpanRef(bool[] values)
        {
            Span<bool> span = values;
            ref bool first = ref ArrayAccess.GetRefAtZero(span);
            int count = 0;
            for (int i = 0; i < span.Length; i++)
            {
                bool value = (i & 1) == 0;
                Unsafe.Add(ref first, i) = value;
                count += value ? 1 : 0;
            }

            return count;
        }

        public static int WriteArrayAccessRef(bool[] values)
        {
            ref bool first = ref ArrayAccess.GetRefAtZero(values);
            int count = 0;
            for (int i = 0; i < values.Length; i++)
            {
                bool value = (i & 1) == 0;
                Unsafe.Add(ref first, i) = value;
                count += value ? 1 : 0;
            }

            return count;
        }
    }
}
