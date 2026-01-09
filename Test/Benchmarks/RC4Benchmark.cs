using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using Test.Main;

namespace Test.Benchmarks
{
    [MemoryDiagnoser]
    [Orderer(SummaryOrderPolicy.FastestToSlowest)]
    [RankColumn]
    public class RC4Benchmark
    {
        private byte[] _data = null!;
        private byte[] _bufRC4 = null!;
        private byte[] _key = null!;

        [Params(65536, 262144, 1048576, 4194304)]
        public int DataSize;

        [GlobalSetup]
        public void Setup()
        {
            var rnd = new Random(12345);
            _data = new byte[DataSize];
            rnd.NextBytes(_data);
            _bufRC4 = new byte[DataSize];
            _key = new byte[16];
            rnd.NextBytes(_key);
        }

        [IterationSetup]
        public void IterationSetup()
        {
            Buffer.BlockCopy(_data, 0, _bufRC4, 0, DataSize);
        }

        [Benchmark(Baseline = true, Description = "RC4 (stack-allocated key)")]
        public void RC4_Original()
        {
            RC4.Process(_bufRC4, _key);
        }

        [Benchmark]
        [BenchmarkCategory("Throughput")]
        public double RC4_MBps() => DataSize / 1048576.0;
    }
}
