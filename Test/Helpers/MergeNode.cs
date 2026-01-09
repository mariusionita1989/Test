using System.Runtime.CompilerServices;

namespace Test.Helpers
{
    public unsafe struct MergeNode
    {
        public int Index;
        public byte* BasePtr;
        public int Length;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool LessThan(ref MergeNode a, ref MergeNode b)
        {
            return AvxComparer.Avx2Compare(a.BasePtr, a.Length, a.Index, b.Index) < 0;
        }
    }
}
