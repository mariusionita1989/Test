using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics.X86;

namespace Test.Helpers
{
    public static unsafe class AvxComparer
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Avx2Compare(byte* basePtr, int len, int i, int j)
        {
            byte* pi = basePtr + i;
            byte* pj = basePtr + j;

            int offset = 0;

            for (; offset + 32 <= len; offset += 32)
            {
                var vi = Avx.LoadVector256(pi + offset);
                var vj = Avx.LoadVector256(pj + offset);

                var cmp = Avx2.CompareEqual(vi, vj);
                int mask = Avx2.MoveMask(cmp);

                // if all 32 bytes match, mask == -1 (all bits set)
                if (mask != -1)
                {
                    uint diffMask = (uint)~mask;
                    int idx = BitOperations.TrailingZeroCount(diffMask);

                    byte bi = *(pi + offset + idx);
                    byte bj = *(pj + offset + idx);

                    return bi.CompareTo(bj);
                }
            }

            for (; offset < len; offset++)
            {
                int d = pi[offset] - pj[offset];
                if (d != 0) return d;
            }

            return 0;
        }
    }
}
