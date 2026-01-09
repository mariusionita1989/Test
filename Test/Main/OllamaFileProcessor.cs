using System.Collections.Concurrent;

namespace Test.Main
{
    public static class OllamaFileProcessor
    {
        public static async Task<IDictionary<string, string>> ProcessFilesAsync(IEnumerable<string> filePaths, string model, int maxDegreeOfParallelism = 4, CancellationToken cancellationToken = default)
        {
            var results = new ConcurrentDictionary<string, string>();

            await Parallel.ForEachAsync(
                filePaths,
                new ParallelOptions
                {
                    MaxDegreeOfParallelism = maxDegreeOfParallelism,
                    CancellationToken = cancellationToken
                },
                async (filePath, ct) =>
                {
                    var content = await File.ReadAllTextAsync(filePath, ct).ConfigureAwait(false);
                    var response = await OllamaClient.ProcessTextAsync(model, content, ct).ConfigureAwait(false);
                    results[filePath] = response;
                });

            return results;
        }
    }
}
