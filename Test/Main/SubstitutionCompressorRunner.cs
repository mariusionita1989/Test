using System.Diagnostics;
using System.Runtime.CompilerServices;
using Test.Helpers;

namespace Test.Main
{
    public static class SubstitutionCompressorRunner
    {
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static void RunMain()
        {
            const int length = 1024;

            // ============================================================
            // 1. Generate random A–D input
            // ============================================================
            char[] srcBuf = new char[length];
            RandomStringGeneratorAToD.FillRandomAtoD(srcBuf);
            string original = new string(srcBuf);

            Console.WriteLine("===== ORIGINAL INPUT STRING =====");
            Console.WriteLine(original);
            Console.WriteLine("=================================");
            Console.WriteLine($"Original length: {original.Length}");
            Console.WriteLine();

            // ============================================================
            // 2. Substitution compression (A–D → A–Z a–z)
            // ============================================================
            var sw = Stopwatch.StartNew();
            string substituted = SubstitutionCompressorAToD.Compress(original, out var dictionary);
            sw.Stop();

            Console.WriteLine($"Substitution length: {substituted.Length}");
            Console.WriteLine($"Substitution ratio: {(double)substituted.Length / original.Length:P2}");
            Console.WriteLine($"Dictionary entries: {dictionary.Count}");
            Console.WriteLine($"Substitution time: {sw.ElapsedMilliseconds} ms");
            Console.WriteLine();

            // ============================================================
            // 3. MTF + rANS encode
            // ============================================================
            sw.Restart();
            byte[] encoded = MtfRans.EncodeWithMtf(substituted.AsSpan());
            sw.Stop();

            Console.WriteLine($"rANS payload size: {encoded.Length}");
            Console.WriteLine($"Total ratio: {(double)encoded.Length / original.Length:P2}");
            Console.WriteLine($"rANS encode time: {sw.ElapsedMilliseconds} ms");
            Console.WriteLine();

            // ============================================================
            // 4. rANS + MTF decode
            // ============================================================
            sw.Restart();
            string decodedSubstituted = MtfRans.DecodeWithMtf(encoded);
            sw.Stop();

            Console.WriteLine($"rANS decode time: {sw.ElapsedMilliseconds} ms");
            Console.WriteLine();

            // ============================================================
            // 5. Reverse substitution
            // ============================================================
            sw.Restart();
            var decompressedMem =
                SubstitutionCompressorAToD.Decompress(decodedSubstituted.AsSpan(), dictionary);
            sw.Stop();

            string final = new string(decompressedMem.Span);

            Console.WriteLine($"Reverse substitution time: {sw.ElapsedMilliseconds} ms");
            Console.WriteLine();

            // ============================================================
            // 6. Display final output
            // ============================================================
            Console.WriteLine("===== FINAL OUTPUT STRING =====");
            Console.WriteLine(final);
            Console.WriteLine("================================");
            Console.WriteLine($"Final length: {final.Length}");
            Console.WriteLine();

            // ============================================================
            // 7. Validation
            // ============================================================
            bool ok = original.AsSpan().SequenceEqual(final);
            Console.WriteLine($"Integrity check: {(ok ? "OK" : "FAILED")}");

            if (!ok)
                throw new InvalidOperationException("Pipeline corruption detected.");
        }
    }
}
