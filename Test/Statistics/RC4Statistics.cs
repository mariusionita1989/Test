using System.Runtime.CompilerServices;

namespace Test.Statistics
{
    public static class RC4Statistics
    {
        public static void Run()
        {
            int[] dataSizes = { 65536, 262144, 1048576, 4194304 }; // bytes
            double[] rc4 = { 667, 589, 667, 565 };    // MB/s
            double[] rc4V1 = { 604, 632, 589, 606 }; // MB/s

            Console.WriteLine("RC4 Throughput Benchmark (MB/s)\n");
            Console.WriteLine("DataSize\tRC4\tRC4_V1");

            for (int i = 0; i < dataSizes.Length; i++)
            {
                Console.WriteLine($"{dataSizes[i],8}\t{rc4[i],3}\t{rc4V1[i],3}");
            }

            Console.WriteLine("\nGraph (approximate):\n");
            double maxMBps = Math.Max(Max(rc4), Max(rc4V1));
            int graphWidth = 50;

            for (int i = 0; i < dataSizes.Length; i++)
            {
                int rc4Bars = (int)(rc4[i] / maxMBps * graphWidth);
                int rc4V1Bars = (int)(rc4V1[i] / maxMBps * graphWidth);

                Console.Write($"{dataSizes[i],8} | ");
                Console.Write(new string('#', rc4Bars));
                Console.Write(" RC4");
                Console.Write(new string(' ', graphWidth - rc4Bars));
                Console.Write(" | ");
                Console.Write(new string('#', rc4V1Bars));
                Console.WriteLine(" RC4_V1");
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public static double Max(double[] arr)
        {
            double max = arr[0];
            foreach (var v in arr) if (v > max) max = v;
            return max;
        }
    }
}
