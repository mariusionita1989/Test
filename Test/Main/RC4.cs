using System.Runtime.CompilerServices;

namespace Test.Main
{
    public static unsafe class RC4
    {
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static void KeySchedule(byte* S, byte* key, int keyLen)
        {
            // Initialize S[0..255]
            for (int i = 0; i < 256; i++)
                S[i] = (byte)i;

            int j = 0;

            // Optimized KSA: tighter loop, register-cached S[i]
            for (int i = 0; i < 256; i++)
            {
                byte si = S[i];
                j = (j + si + key[i % keyLen]) & 0xFF;

                // swap S[i], S[j]
                byte sj = S[j];
                S[i] = sj;
                S[j] = si;
            }
        }

        /// <summary>
        /// Fastest fully-pure RC4 (compatible with all previous versions).
        /// </summary>
        [SkipLocalsInit]
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void Process(Span<byte> data, ReadOnlySpan<byte> key)
        {
            // Stack-allocated 256-byte S-box
            byte* S = stackalloc byte[256];

            // Key on stack (hot)
            byte* kptr = stackalloc byte[key.Length];
            for (int i = 0; i < key.Length; i++)
                kptr[i] = key[i];

            KeySchedule(S, kptr, key.Length);

            int iIdx = 0;
            int jIdx = 0;

            int len = data.Length;
            int k = 0;

            fixed (byte* pdata = data)
            {
                // Unrolled by 8 for maximum speed
                for (; k <= len - 8; k += 8)
                {
                    // ROUND 1
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;
                    byte si = S[iIdx];
                    byte sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;
                    pdata[k] ^= S[(si + sj) & 0xFF];

                    // ROUND 2
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;
                    si = S[iIdx];
                    sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;
                    pdata[k + 1] ^= S[(si + sj) & 0xFF];

                    // ROUND 3
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;
                    si = S[iIdx];
                    sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;
                    pdata[k + 2] ^= S[(si + sj) & 0xFF];

                    // ROUND 4
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;
                    si = S[iIdx];
                    sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;
                    pdata[k + 3] ^= S[(si + sj) & 0xFF];

                    // ROUND 5
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;
                    si = S[iIdx];
                    sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;
                    pdata[k + 4] ^= S[(si + sj) & 0xFF];

                    // ROUND 6
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;
                    si = S[iIdx];
                    sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;
                    pdata[k + 5] ^= S[(si + sj) & 0xFF];

                    // ROUND 7
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;
                    si = S[iIdx];
                    sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;
                    pdata[k + 6] ^= S[(si + sj) & 0xFF];

                    // ROUND 8
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;
                    si = S[iIdx];
                    sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;
                    pdata[k + 7] ^= S[(si + sj) & 0xFF];
                }

                // Tail (0–7 bytes)
                for (; k < len; k++)
                {
                    iIdx = (iIdx + 1) & 0xFF;
                    jIdx = (jIdx + S[iIdx]) & 0xFF;

                    byte si = S[iIdx];
                    byte sj = S[jIdx];
                    S[iIdx] = sj;
                    S[jIdx] = si;

                    pdata[k] ^= S[(si + sj) & 0xFF];
                }
            }
        }
    }
}
