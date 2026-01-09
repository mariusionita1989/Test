using System.Buffers;
using System.Runtime.CompilerServices;

namespace Test.Main
{
    public static class RansBigram
    {
        private const uint RANS_L = 1u << 23;
        private const int SYMBOL_COUNT = 256;     // 16 × 16
        private const int FREQ_BITS = 8;          // total freq = 256
        private const uint TOTAL_FREQ = 1u << FREQ_BITS;
        private static readonly byte[] Freq = new byte[SYMBOL_COUNT];
        private static readonly uint[] Start = new uint[SYMBOL_COUNT];
        private static readonly byte[] DecodeLut = new byte[TOTAL_FREQ];

        // ============================================================
        // INIT
        // ============================================================
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        static RansBigram()
        {
            for (int i = 0; i < SYMBOL_COUNT; i++)
                Freq[i] = 1;
            uint acc = 0;
            for (int i = 0; i < SYMBOL_COUNT; i++)
            {
                Start[i] = acc;
                DecodeLut[acc] = (byte)i;
                acc++;
            }
        }

        // ============================================================
        // SYMBOL MAPPING
        // ============================================================
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte BigramToSymbol(char a, char b) => (byte)(((a - 'A') << 4) | (b - 'A'));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void SymbolToBigram(byte s, out char a, out char b)
        {
            a = (char)('A' + (s >> 4));
            b = (char)('A' + (s & 0x0F));
        }

        // ============================================================
        // ENCODE
        // ============================================================
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static byte[] Encode(ReadOnlySpan<char> input)
        {
            int charLen = input.Length;
            int symbolCount = (charLen + 1) >> 1;   // ceil(len/2)
            int maxPayload = (symbolCount << 1) + 16;
            byte[] buffer = ArrayPool<byte>.Shared.Rent(4 + maxPayload);
            Span<byte> span = buffer;
            span[0] = (byte)(charLen >> 24);
            span[1] = (byte)(charLen >> 16);
            span[2] = (byte)(charLen >> 8);
            span[3] = (byte)(charLen);
            int payloadStart = EncodePayload(input, span.Slice(4), out int payloadLen);
            byte[] result = new byte[4 + payloadLen];
            span.Slice(0, 4).CopyTo(result);
            span.Slice(4 + payloadStart, payloadLen).CopyTo(result.AsSpan(4));
            ArrayPool<byte>.Shared.Return(buffer);
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static int EncodePayload(ReadOnlySpan<char> input, Span<byte> output, out int payloadLen)
        {
            uint state = RANS_L;
            int pos = output.Length;
            int i = input.Length - 1;
            while (i >= 0)
            {
                char b = input[i--];
                char a = (i >= 0) ? input[i--] : 'A'; // pad if odd
                byte sym = BigramToSymbol(a, b);
                uint f = 1;
                uint st = Start[sym];
                uint maxState = ((RANS_L >> FREQ_BITS) << 8) * f;
                while (state >= maxState)
                {
                    output[--pos] = (byte)state;
                    state >>= 8;
                }

                state = (state * TOTAL_FREQ) + st;
            }

            for (int k = 0; k < 4; k++)
            {
                output[--pos] = (byte)state;
                state >>= 8;
            }

            payloadLen = output.Length - pos;
            return pos;
        }

        // ============================================================
        // DECODE
        // ============================================================
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static string Decode(ReadOnlySpan<byte> encoded)
        {
            int charLen = (encoded[0] << 24) | (encoded[1] << 16) | (encoded[2] << 8) | encoded[3];
            ReadOnlySpan<byte> payload = encoded.Slice(4);
            int idx = 0;
            uint state = ((uint)payload[idx++] << 24) | ((uint)payload[idx++] << 16) | ((uint)payload[idx++] << 8) | payload[idx++];
            Span<char> output = charLen <= 1024 ? stackalloc char[charLen] : new char[charLen];
            int outPos = 0;
            while (outPos < charLen)
            {
                uint slot = state & (TOTAL_FREQ - 1);
                byte sym = DecodeLut[slot];
                SymbolToBigram(sym, out char a, out char b);
                output[outPos++] = a;
                if (outPos < charLen)
                    output[outPos++] = b;

                state = state >> FREQ_BITS;
                while (state < RANS_L && idx < payload.Length)
                    state = (state << 8) | payload[idx++];
            }

            return new string(output);
        }
    }
}
