using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics.X86;

namespace Test.Main
{
    public unsafe class ChaCha20
    {
        private readonly uint[] _state = new uint[16];
        private const int BlockSize = 64;
        private readonly uint _nonce0, _nonce1, _nonce2;

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public ChaCha20(byte[] key, byte[] nonce)
        {
            if (key is null || key.Length != 32)
                ThrowInvalidKey();
            if (nonce is null || nonce.Length != 12)
                ThrowInvalidNonce();

            _state[0] = 0x61707865u;
            _state[1] = 0x3320646eu;
            _state[2] = 0x79622d32u;
            _state[3] = 0x6b206574u;
            ReadOnlySpan<byte> keySpan = key;
            ReadOnlySpan<byte> nonceSpan = nonce;

            for (int i = 0; i < 8; i++)
                _state[4 + i] = Unsafe.ReadUnaligned<uint>(ref Unsafe.AsRef(in keySpan[i << 2]));

            _nonce0 = Unsafe.ReadUnaligned<uint>(ref Unsafe.AsRef(in nonceSpan[0]));
            _nonce1 = Unsafe.ReadUnaligned<uint>(ref Unsafe.AsRef(in nonceSpan[4]));
            _nonce2 = Unsafe.ReadUnaligned<uint>(ref Unsafe.AsRef(in nonceSpan[8]));
            _state[12] = 0;
            _state[13] = _nonce0;
            _state[14] = _nonce1;
            _state[15] = _nonce2;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint Rotl(uint v, int c) => (v << c) | (v >> (32 - c));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void QuarterRound(ref uint a, ref uint b, ref uint c, ref uint d)
        {
            a += b; d ^= a; d = Rotl(d, 16);
            c += d; b ^= c; b = Rotl(b, 12);
            a += b; d ^= a; d = Rotl(d, 8);
            c += d; b ^= c; b = Rotl(b, 7);
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public void Encrypt(Span<byte> data)
        {
            if (!Avx2.IsSupported)
                ThrowAvx2NotSupported();

            int length = data.Length;
            if (length == 0) return;
            int fullBlockCount = length / BlockSize;
            int remainder = length % BlockSize;

            for (int i = 0; i < fullBlockCount; i++)
            {
                ChaChaSingleBlockXor(data.Slice(i * BlockSize, BlockSize), (uint)i);
            }

            if (remainder != 0)
            {
                ChaChaSingleBlockXor(data.Slice(fullBlockCount * BlockSize, remainder), (uint)fullBlockCount);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void ChaChaSingleBlockXor(Span<byte> data, uint counter)
        {
            Span<byte> keystream = stackalloc byte[BlockSize];
            ChaChaSingleBlockInternal(keystream, counter);
            for (int i = 0; i < data.Length; i++)
                data[i] ^= keystream[i];
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private void ChaChaSingleBlockInternal(Span<byte> output, uint counter)
        {
            Span<uint> x = stackalloc uint[16];
            for (int i = 0; i < 16; i++)
                x[i] = _state[i];
            x[12] = counter;

            for (int round = 0; round < 10; round++)
            {
                QuarterRound(ref x[0], ref x[4], ref x[8], ref x[12]);
                QuarterRound(ref x[1], ref x[5], ref x[9], ref x[13]);
                QuarterRound(ref x[2], ref x[6], ref x[10], ref x[14]);
                QuarterRound(ref x[3], ref x[7], ref x[11], ref x[15]);
                QuarterRound(ref x[0], ref x[5], ref x[10], ref x[15]);
                QuarterRound(ref x[1], ref x[6], ref x[11], ref x[12]);
                QuarterRound(ref x[2], ref x[7], ref x[8], ref x[13]);
                QuarterRound(ref x[3], ref x[4], ref x[9], ref x[14]);
            }

            ref byte dst = ref MemoryMarshal.GetReference(output);
            for (int i = 0; i < 16; i++)
            {
                uint value = x[i] + _state[i];
                Unsafe.WriteUnaligned(ref Unsafe.Add(ref dst, i << 2), value);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public void Decrypt(Span<byte> data) => Encrypt(data);

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowInvalidKey() => throw new ArgumentException("Key must be 32 bytes.", "key");

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowInvalidNonce() => throw new ArgumentException("Nonce must be 12 bytes.", "nonce");

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ThrowAvx2NotSupported() => throw new PlatformNotSupportedException("AVX2 is required.");
    }
}
