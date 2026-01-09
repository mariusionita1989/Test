using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using System.Security.Cryptography;
using Test.Main;

namespace Test.Benchmarks
{
    [MemoryDiagnoser]
    [Orderer(SummaryOrderPolicy.FastestToSlowest)]
    [RankColumn]
    public class AesGcmBenchmark
    {
        [Params(1024, 4096, 16384, 65536, 262144)]
        public int DataSize;
        private AesGcm? _baselineAes;
        private byte[]? _plaintext;
        private byte[]? _cipherBaseline;
        private byte[]? _tagBaseline;
        private byte[]? _nonceBaseline;
        private byte[]? _outputBaseline;
        private ArraySegment<byte> _aesBufSegment;
        private byte[]? _aesOutput;
        private byte[] _masterKey = new byte[32];

        // =====================================================================
        // GLOBAL SETUP
        // =====================================================================
        [GlobalSetup]
        public void Setup()
        {
            RandomNumberGenerator.Fill(_masterKey);
            _plaintext = new byte[DataSize];
            RandomNumberGenerator.Fill(_plaintext);
            _baselineAes = new AesGcm(_masterKey, 16);
            _cipherBaseline = new byte[DataSize];
            _nonceBaseline = new byte[12];
            _tagBaseline = new byte[16];
            _outputBaseline = new byte[DataSize];
            _aesOutput = new byte[DataSize];
            CustomAesGcm.SetKey(_masterKey);
        }

        // =====================================================================
        // ITERATION SETUP
        // (Pre-generate ciphertext for Decrypt benchmarks)
        // =====================================================================
        [IterationSetup]
        public void IterationSetup()
        {
            RandomNumberGenerator.Fill(_nonceBaseline!);
            _baselineAes!.Encrypt(_nonceBaseline!, _plaintext!, _cipherBaseline!, _tagBaseline!);
            _aesBufSegment = CustomAesGcm.EncryptPooled(_plaintext);
        }

        // =====================================================================
        // BASELINE .NET AES-GCM
        // =====================================================================
        [Benchmark]
        public void Encrypt_Baseline()
        {
            Span<byte> nonce = stackalloc byte[12];
            RandomNumberGenerator.Fill(nonce);
            Span<byte> tag = stackalloc byte[16];
            _baselineAes!.Encrypt(nonce, _plaintext!, _cipherBaseline!, tag);
        }

        [Benchmark]
        public void Decrypt_Baseline()
        {
            _baselineAes!.Decrypt(_nonceBaseline!, _cipherBaseline!, _tagBaseline!, _outputBaseline!);
        }

        // =====================================================================
        // CustomAesGcm (ThreadLocal<AesGcm>)
        // =====================================================================
        [Benchmark]
        public void Encrypt_CustomAesGcm()
        {
            var seg = CustomAesGcm.EncryptPooled(_plaintext);
            CustomAesGcm.ReturnBuffer(seg);
        }

        [Benchmark]
        public void Decrypt_CustomAesGcm()
        {
            CustomAesGcm.DecryptPooled(_aesBufSegment.AsSpan(0, _aesBufSegment.Count), _aesOutput!.AsSpan(0, DataSize));
        }
    }
}
