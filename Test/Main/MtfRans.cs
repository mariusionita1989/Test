using System.Buffers;
using System.Runtime.CompilerServices;

namespace Test.Main
{
    public static class MtfRans
    {
        private const uint RANS_L = 1u << 23;
        private const int SYMBOL_COUNT = 52;
        private const int FREQ_BITS = 10;
        private const uint TOTAL_FREQ = 1u << FREQ_BITS;
        private static readonly ushort[] Freq = new ushort[SYMBOL_COUNT];
        private static readonly uint[] Start = new uint[SYMBOL_COUNT];
        private static readonly byte[] DecodeLut = new byte[TOTAL_FREQ];

        // ================= STATIC INIT =================
        static MtfRans()
        {
            for (int i = 0; i < SYMBOL_COUNT; i++)
                Freq[i] = (ushort)(i < 36 ? 20 : 19);

            uint acc = 0;
            for (int i = 0; i < SYMBOL_COUNT; i++)
            {
                Start[i] = acc;
                ushort f = Freq[i];
                for (uint j = 0; j < f; j++)
                    DecodeLut[acc + j] = (byte)i;
                acc += f;
            }

            if (acc != TOTAL_FREQ)
                throw new InvalidOperationException("Frequency table mismatch");
        }

        // ================= SYMBOL MAP =================
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte C2S(char c)
            => (uint)(c - 'A') < 26 ? (byte)(c - 'A') : (byte)(26 + (c - 'a'));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static char S2C(byte s)
            => s < 26 ? (char)('A' + s) : (char)('a' + (s - 26));

        // ================= MTF =================
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void InitMtf(Span<byte> mtf)
        {
            for (byte i = 0; i < SYMBOL_COUNT; i++)
                mtf[i] = i;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte MtfStep(byte sym, Span<byte> mtf)
        {
            int i = 0;
            while (mtf[i] != sym) i++;
            for (; i > 0; i--) mtf[i] = mtf[i - 1];
            mtf[0] = sym;
            return sym;
        }

        // ================= PUBLIC API =================
        public static byte[] EncodeWithMtf(ReadOnlySpan<char> input)
            => EncodeInternal(input, true);

        public static byte[] EncodePlain(ReadOnlySpan<char> input)
            => EncodeInternal(input, false);

        public static string DecodeWithMtf(ReadOnlySpan<byte> encoded)
            => DecodeInternal(encoded, true);

        public static string DecodePlain(ReadOnlySpan<byte> encoded)
            => DecodeInternal(encoded, false);

        // ================= ENCODE =================
        private static byte[] EncodeInternal(ReadOnlySpan<char> input, bool mtfEnabled)
        {
            int len = input.Length;
            byte[] rented = ArrayPool<byte>.Shared.Rent(4 + (len << 1) + 16);
            Span<byte> buf = rented;

            buf[0] = (byte)(len >> 24);
            buf[1] = (byte)(len >> 16);
            buf[2] = (byte)(len >> 8);
            buf[3] = (byte)len;

            Span<byte> symbols = len <= 1024 ? stackalloc byte[len] : new byte[len];
            if (mtfEnabled)
            {
                Span<byte> mtf = stackalloc byte[SYMBOL_COUNT];
                InitMtf(mtf);
                for (int i = 0; i < len; i++)
                    symbols[i] = MtfStep(C2S(input[i]), mtf);
            }
            else
            {
                for (int i = 0; i < len; i++)
                    symbols[i] = C2S(input[i]);
            }

            int start = EncodePayload(symbols, buf.Slice(4), out int payloadLen);

            byte[] result = new byte[4 + payloadLen];
            buf[..4].CopyTo(result);
            buf.Slice(4 + start, payloadLen).CopyTo(result.AsSpan(4));

            ArrayPool<byte>.Shared.Return(rented);
            return result;
        }

        private static int EncodePayload(ReadOnlySpan<byte> symbols, Span<byte> output, out int payloadLen)
        {
            uint state = RANS_L;
            int pos = output.Length;

            for (int i = symbols.Length - 1; i >= 0; i--)
            {
                byte s = symbols[i];
                uint f = Freq[s], st = Start[s];
                uint max = ((RANS_L >> FREQ_BITS) << 8) * f;

                while (state >= max)
                {
                    output[--pos] = (byte)state;
                    state >>= 8;
                }

                state = (state / f) * TOTAL_FREQ + st + (state % f);
            }

            for (int i = 0; i < 4; i++)
            {
                output[--pos] = (byte)state;
                state >>= 8;
            }

            payloadLen = output.Length - pos;
            return pos;
        }

        // ================= DECODE =================
        private static string DecodeInternal(ReadOnlySpan<byte> encoded, bool mtfEnabled)
        {
            int len = (encoded[0] << 24) | (encoded[1] << 16) | (encoded[2] << 8) | encoded[3];
            ReadOnlySpan<byte> payload = encoded.Slice(4);
            int p = 0;

            uint state =
                ((uint)payload[p++] << 24) |
                ((uint)payload[p++] << 16) |
                ((uint)payload[p++] << 8) |
                payload[p++];

            Span<char> output = len <= 1024 ? stackalloc char[len] : new char[len];

            Span<byte> mtf = mtfEnabled ? stackalloc byte[SYMBOL_COUNT] : default;
            if (mtfEnabled) InitMtf(mtf);

            for (int i = 0; i < len; i++)
            {
                uint slot = state & (TOTAL_FREQ - 1);
                byte sym = DecodeLut[slot];

                state = (state / TOTAL_FREQ) * Freq[sym] + (slot - Start[sym]);
                while (state < RANS_L && p < payload.Length)
                    state = (state << 8) | payload[p++];

                if (mtfEnabled)
                    sym = MtfStep(sym, mtf);

                output[i] = S2C(sym);
            }

            return new string(output);
        }
    }
}
