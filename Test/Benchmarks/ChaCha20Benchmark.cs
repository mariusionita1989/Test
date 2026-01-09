using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using Test.Main;

namespace Test.Benchmarks
{
    [MemoryDiagnoser]
    [Orderer(SummaryOrderPolicy.FastestToSlowest)]
    [RankColumn]
    public class ChaCha20Benchmark
    {
        private byte[] key = Array.Empty<byte>();
        private byte[] nonce = Array.Empty<byte>();
        private byte[] plaintext = Array.Empty<byte>();
        private ChaCha20 chacha = null!;

        [Params(64, 1024, 16384, 1048576)]
        public int DataSize;

        [GlobalSetup]
        public void Setup()
        {
            key = new byte[32];
            nonce = new byte[12];
            plaintext = new byte[DataSize];
            var rng = new Random(42);
            rng.NextBytes(key);
            rng.NextBytes(nonce);
            rng.NextBytes(plaintext);
            chacha = new ChaCha20(key, nonce);
        }

        [Benchmark]
        public byte[] ChaCha20_Encrypt()
        {
            byte[] data = (byte[])plaintext.Clone();
            chacha.Encrypt(data.AsSpan());
            return data;
        }

        [Benchmark]
        public byte[] ChaCha20_Decrypt()
        {
            byte[] data = (byte[])plaintext.Clone();
            chacha.Decrypt(data.AsSpan());
            return data;
        }
    }
}
