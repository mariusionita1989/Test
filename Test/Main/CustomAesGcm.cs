using System.Buffers;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;

namespace Test.Main
{
    public static class CustomAesGcm
    {
        private const int NonceSize = 12; // NIST-recommended for GCM
        private const int TagSize = 16;   // Required and enforced by .NET AesGcm
        private static readonly ThreadLocal<AesGcm> _aesTls = new(() => new AesGcm(new byte[32], TagSize));

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void SetKey(ReadOnlySpan<byte> key)
        {
            if (key.Length != 32)
                throw new ArgumentException("Key must be 32 bytes.", nameof(key));
            var aes = _aesTls.Value!;
            aes.Dispose();
            _aesTls.Value = new AesGcm(key, TagSize);
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static ArraySegment<byte> EncryptPooled(ReadOnlySpan<byte> plaintext)
        {
            int totalLength = plaintext.Length + NonceSize + TagSize;
            byte[] buffer = ArrayPool<byte>.Shared.Rent(totalLength);
            Span<byte> output = buffer.AsSpan(0, totalLength);
            Span<byte> ciphertext = output.Slice(0, plaintext.Length);
            Span<byte> nonce = output.Slice(plaintext.Length, NonceSize);
            Span<byte> tag = output.Slice(plaintext.Length + NonceSize, TagSize);
            RandomNumberGenerator.Fill(nonce);
            _aesTls.Value!.Encrypt(nonce, plaintext, ciphertext, tag);
            return new ArraySegment<byte>(buffer, 0, totalLength);
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void DecryptPooled(ReadOnlySpan<byte> input, Span<byte> plaintext)
        {
            if (input.Length < NonceSize + TagSize)
                throw new ArgumentException("Input too small.");
            int ciphertextLength = input.Length - NonceSize - TagSize;
            if (plaintext.Length < ciphertextLength)
                throw new ArgumentException("Plaintext buffer too small.");
            ReadOnlySpan<byte> ciphertext = input.Slice(0, ciphertextLength);
            ReadOnlySpan<byte> nonce = input.Slice(ciphertextLength, NonceSize);
            ReadOnlySpan<byte> tag = input.Slice(ciphertextLength + NonceSize, TagSize);
            _aesTls.Value!.Decrypt(nonce, ciphertext, tag, plaintext);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void ReturnBuffer(ArraySegment<byte> segment)
        {
            if (segment.Array is not null)
                ArrayPool<byte>.Shared.Return(segment.Array, clearArray: true);
        }
    }
}
