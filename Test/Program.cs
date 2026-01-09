using BenchmarkDotNet.Running;
using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Test.Benchmarks;
using Test.Helpers;
using Test.Main;

public static class Program
{
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static async Task Main(string[] args)
    {
        //BenchmarkRunner.Run<RC4Benchmark>();
        //BenchmarkRunner.Run<ChaCha20Benchmark>();
        //BenchmarkRunner.Run<AesGcmBenchmark>();
        //BenchmarkRunner.Run<GZipSizeBenchmark>();
        //BenchmarkRunner.Run<DeflateBenchmark>();
        //BenchmarkRunner.Run<BrotliBenchmark>();
        //BenchmarkRunner.Run<ZlibBenchmark>();
        //BenchmarkRunner.Run<Lz4CompressionBenchmark>();
        //BenchmarkRunner.Run<ZstdBenchmarks>();
        //BenchmarkRunner.Run<LzmaBenchmark>();
        //BenchmarkRunner.Run<RandomStringGeneratorBenchmark>();
        //BenchmarkRunner.Run<BwtAToPBenchmark>();
        //BenchmarkRunner.Run<Lz77Benchmark>();
        //BenchmarkRunner.Run<MtfAtoPBenchmark>();
        //BenchmarkRunner.Run<RansBenchmark>();
        //BenchmarkRunner.Run<SubstitutionCompressorBenchmarks>();
        //BenchmarkRunner.Run<SubstitutionCompressorBenchmarkAToD>();

        const string rootPath = @"C:\Users\Marius\Desktop\ImprovedBwt";
        const string model = "qwen2.5-coder:3b"; // change to your installed Ollama model
        const int maxParallelism = 4;

        if (!Directory.Exists(rootPath))
        {
            Console.Error.WriteLine($"Directory not found: {rootPath}");
            return;
        }

        var csFiles = Directory
            .EnumerateFiles(rootPath, "*.cs", SearchOption.AllDirectories)
            .ToArray();

        if (csFiles.Length == 0)
        {
            Console.WriteLine("No .cs files found.");
            return;
        }

        Console.WriteLine($"Found {csFiles.Length} .cs files. Processing...");
        using var cts = new CancellationTokenSource();

        try
        {
            var results = await OllamaFileProcessor.ProcessFilesAsync(
                csFiles,
                model,
                maxParallelism,
                cts.Token);

            foreach (var (file, response) in results)
            {
                Console.WriteLine("--------------------------------------------------");
                Console.WriteLine($"FILE: {file}");
                Console.WriteLine("RESPONSE:");
                Console.WriteLine(response);
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Operation canceled.");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Processing failed:");
            Console.Error.WriteLine(ex);
        }
    }
}
