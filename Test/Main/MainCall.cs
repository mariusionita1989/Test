using System.Buffers;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text;
using Test.Helpers;

namespace Test.Main
{
    public static class MainCall
    {
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void RunZstd()
        {
            int length = 1024 * 1024;
            char[] charBuffer = new char[length];
            RandomStringGenerator.FillRandomAtoP(charBuffer);
            Console.WriteLine($"Compress string using ZStd ...");
            string originalString = new string(charBuffer);
            byte[] data = Encoding.UTF8.GetBytes(originalString);
            byte[] compressed = Zstd.Compress(data, compressionLevel: 22);
            Console.WriteLine($"Compressed size (byte array): {compressed.Length}");
            byte[] decompressed = Zstd.Decompress(compressed);
            string decompressedString = Encoding.UTF8.GetString(decompressed);
            Console.WriteLine("Decompressed string matches original: " + (originalString == decompressedString));
            int maxCompressedLength = compressed.Length; // approximate upper bound
            byte[] rentedBuffer = ArrayPool<byte>.Shared.Rent(maxCompressedLength);

            try
            {
                int actualCompressedSize;
                {
                    byte[] tempCompressed = Zstd.Compress(data, compressionLevel: 5);
                    tempCompressed.AsSpan().CopyTo(rentedBuffer);
                    actualCompressedSize = tempCompressed.Length;
                }

                int decompressedSize = data.Length;
                Span<byte> decompressedSpan = new byte[decompressedSize];
                {
                    byte[] tempDecompressed = Zstd.Decompress(rentedBuffer.AsSpan(0, actualCompressedSize).ToArray());
                    tempDecompressed.AsSpan().CopyTo(decompressedSpan);
                }

                string decompressedZeroAlloc = Encoding.UTF8.GetString(decompressedSpan);
                Console.WriteLine("Decompressed string matches original (zero-allocation style): " + (originalString == decompressedZeroAlloc));
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rentedBuffer, clearArray: true);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void RunBrotli()
        {
            int length = 1024 * 1024; // 1 MB
            char[] charBuffer = new char[length];
            RandomStringGenerator.FillRandomAtoP(charBuffer);
            string originalString = new string(charBuffer);
            Console.WriteLine($"Compress string using Brotli ...");
            byte[] compressedBytes = BrotliCompressBytes(originalString);
            Console.WriteLine($"Compressed size (bytes): {compressedBytes.Length}");
            string decompressedString = BrotliDecompressBytes(compressedBytes);
            Console.WriteLine("Decompressed string matches original: " + (originalString == decompressedString));
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static byte[] BrotliCompressBytes(string text)
        {
            int maxUtf8ByteCount = Encoding.UTF8.GetMaxByteCount(text.Length);
            byte[] rentedBuffer = ArrayPool<byte>.Shared.Rent(maxUtf8ByteCount);
            try
            {
                int actualByteCount = Encoding.UTF8.GetBytes(text, 0, text.Length, rentedBuffer, 0);
                byte[] outputBuffer = ArrayPool<byte>.Shared.Rent(actualByteCount + 1024); // extra space
                int compressedLength;
                using (var ms = new MemoryStream(outputBuffer))
                using (var brotli = new BrotliStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                {
                    brotli.Write(rentedBuffer, 0, actualByteCount);
                    brotli.Flush();
                    compressedLength = (int)ms.Position;
                }
                byte[] result = new byte[compressedLength];
                Array.Copy(outputBuffer, result, compressedLength);
                ArrayPool<byte>.Shared.Return(outputBuffer, clearArray: true);
                return result;
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rentedBuffer);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        private static string BrotliDecompressBytes(byte[] compressedData)
        {
            byte[] rentedOutput = ArrayPool<byte>.Shared.Rent(compressedData.Length << 2); // estimated max size
            try
            {
                int totalRead = 0;
                using (var ms = new MemoryStream(compressedData))
                using (var brotli = new BrotliStream(ms, CompressionMode.Decompress))
                {
                    int bytesRead;
                    while ((bytesRead = brotli.Read(rentedOutput, totalRead, rentedOutput.Length - totalRead)) > 0)
                    {
                        totalRead += bytesRead;
                        if (totalRead >= rentedOutput.Length)
                        {
                            // Grow buffer
                            var newBuffer = ArrayPool<byte>.Shared.Rent(rentedOutput.Length * 2);
                            Array.Copy(rentedOutput, 0, newBuffer, 0, rentedOutput.Length);
                            ArrayPool<byte>.Shared.Return(rentedOutput, clearArray: true);
                            rentedOutput = newBuffer;
                        }
                    }
                }

                return Encoding.UTF8.GetString(rentedOutput, 0, totalRead);
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rentedOutput, clearArray: true);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void RunZlib()
        {
            int length = 1024 * 1024;
            char[] charBuffer = new char[length];
            RandomStringGenerator.FillRandomAtoP(charBuffer);
            Console.WriteLine("Compress string using Zlib ...");
            string originalString = new string(charBuffer);
            byte[] data = Encoding.UTF8.GetBytes(originalString);
            ZlibBuffer compressed = Zlib.Compress(data, CompressionLevel.SmallestSize);
            Console.WriteLine($"Compressed size (bytes): {compressed.Length}");
            ZlibBuffer decompressed = Zlib.Decompress(compressed.Buffer.AsSpan(0, compressed.Length));
            string decompressedString = Encoding.UTF8.GetString(decompressed.Buffer, 0, decompressed.Length);
            Console.WriteLine("Decompressed string matches original: " + (originalString == decompressedString));
            ArrayPool<byte>.Shared.Return(compressed.Buffer, clearArray: true);
            ArrayPool<byte>.Shared.Return(decompressed.Buffer, clearArray: true);
            ZlibBuffer compressed2 = Zlib.Compress(data, CompressionLevel.Fastest);
            ZlibBuffer decompressed2 = Zlib.Decompress(compressed2.Buffer.AsSpan(0, compressed2.Length));
            string decompressedZeroAlloc = Encoding.UTF8.GetString(decompressed2.Buffer, 0, decompressed2.Length);
            Console.WriteLine("Decompressed string matches original (zero-allocation style): " + (originalString == decompressedZeroAlloc));
            ArrayPool<byte>.Shared.Return(compressed2.Buffer, clearArray: true);
            ArrayPool<byte>.Shared.Return(decompressed2.Buffer, clearArray: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void RunLz4()
        {
            int length = 1024 * 1024;
            char[] charBuffer = new char[length];
            RandomStringGenerator.FillRandomAtoP(charBuffer);
            Console.WriteLine("Compress string using LZ4 ...");
            string originalString = new string(charBuffer);
            byte[] input = Encoding.UTF8.GetBytes(originalString);
            int maxCompressed = input.Length + (input.Length / 255) + 16;
            byte[] compressedBuffer = ArrayPool<byte>.Shared.Rent(maxCompressed);
            int compressedLength = Lz4.Compress(input, compressedBuffer.AsSpan());
            Console.WriteLine($"Compressed size (bytes): {compressedLength}");
            byte[] decompressedBuffer = ArrayPool<byte>.Shared.Rent(input.Length);
            int decompressedLength = Lz4.Decompress(compressedBuffer.AsSpan(0, compressedLength), decompressedBuffer.AsSpan());
            string decompressedString = Encoding.UTF8.GetString(decompressedBuffer, 0, decompressedLength);
            Console.WriteLine("Decompressed string matches original: " + (originalString == decompressedString));
            ArrayPool<byte>.Shared.Return(compressedBuffer, clearArray: true);
            ArrayPool<byte>.Shared.Return(decompressedBuffer, clearArray: true);
            byte[] compressed2 = ArrayPool<byte>.Shared.Rent(maxCompressed);
            int compressedLen2 = Lz4.Compress(input, compressed2);
            byte[] decompressed2 = ArrayPool<byte>.Shared.Rent(input.Length);
            int decompressedLen2 = Lz4.Decompress(compressed2.AsSpan(0, compressedLen2),decompressed2);
            string decompressedZeroAlloc = Encoding.UTF8.GetString(decompressed2, 0, decompressedLen2);
            Console.WriteLine("Decompressed string matches original (zero-allocation style): " + (originalString == decompressedZeroAlloc));
            ArrayPool<byte>.Shared.Return(compressed2, clearArray: true);
            ArrayPool<byte>.Shared.Return(decompressed2, clearArray: true);
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void RunLzma()
        {
            const int length = 1024 * 1024;
            char[] charBuffer = new char[length];
            RandomStringGenerator.FillRandomAtoP(charBuffer);
            Console.WriteLine("Compress string using LZMA ...");
            string originalString = new string(charBuffer);
            byte[] input = Encoding.UTF8.GetBytes(originalString);
            byte[] compressed = Lzma.Compress(input);
            Console.WriteLine($"Compressed size (bytes): {compressed.Length}");
            byte[] decompressed = Lzma.Decompress(compressed);
            string decompressedString = Encoding.UTF8.GetString(decompressed);
            Console.WriteLine("Decompressed string matches original: " + (originalString == decompressedString));
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void RunRans()
        {
            const int length = 1024 * 1024;
            char[] charBuffer = new char[length];
            RandomStringGenerator.FillRandomAtoP(charBuffer);
            Console.WriteLine("Compress string using BWT + rANS ...");
            string originalString = new string(charBuffer);
            string bwtString = BwtAToP.Encode(originalString.AsSpan());
            byte[] compressed = Rans.Encode(bwtString.AsSpan());
            Console.WriteLine($"Compressed size (bytes): {compressed.Length}");
            string decodedBwtString = Rans.Decode(compressed);
            string decompressedString = BwtAToP.Decode(decodedBwtString.AsSpan());
            Console.WriteLine("Decompressed string matches original: " + (originalString == decompressedString));
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void RunBigramRans()
        {
            const int length = 1024 * 1024;
            char[] charBuffer = new char[length];
            RandomStringGenerator.FillRandomAtoP(charBuffer);
            Console.WriteLine("Compress string using Bigram rANS ...");
            string originalString = new string(charBuffer);
            byte[] compressed = RansBigram.Encode(originalString.AsSpan());
            Console.WriteLine($"Compressed size (bytes): {compressed.Length}");
            string decompressedString = RansBigram.Decode(compressed);
            Console.WriteLine("Decompressed string matches original: " + (originalString == decompressedString));
        }
    }
}
