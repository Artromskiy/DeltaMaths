using System.Numerics;
using System.Runtime.CompilerServices;

namespace Delta
{
    internal static class VectorMemory
    {
        // Loads every lane in Vector<T>; partial-value callers discard lanes past the logical value.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static Vector<T> LoadUnsafe<T>(ref T source)
            where T : struct
        {
#if NET8_0_OR_GREATER
            return Vector.LoadUnsafe(ref source);
#else
            return Unsafe.As<T, Vector<T>>(ref source);
#endif
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal static void StoreUnsafe<T>(Vector<T> value, ref T destination)
            where T : struct
        {
#if NET8_0_OR_GREATER
            Vector.StoreUnsafe(value, ref destination);
#else
            Unsafe.As<T, Vector<T>>(ref destination) = value;
#endif
        }
    }
}
