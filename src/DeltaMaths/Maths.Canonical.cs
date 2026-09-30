using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Delta
{
    /// <summary>Managed scalar mathematics operations and vectorization configuration.</summary>
    public static partial class Maths
    {
        private const string VectorizeSwitchName = "DeltaMaths.Vectorize";
        private static readonly bool VectorizeEnabled = ReadVectorizeSwitch();

        /// <summary>Enables hardware-accelerated generated vector and matrix arithmetic when its data layout supports it.</summary>
        /// <remarks>Set the <c>DeltaMaths.Vectorize</c> AppContext switch before first access; it defaults to <see langword="true"/>.</remarks>
        [FeatureSwitchDefinition(VectorizeSwitchName)]
        public static bool Vectorize
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get => VectorizeEnabled;
        }

        private static bool ReadVectorizeSwitch() =>
            AppContext.TryGetSwitch(VectorizeSwitchName, out var enabled) ? enabled : true;
    }
}
