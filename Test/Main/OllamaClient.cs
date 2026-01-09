using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Test.Helpers;

namespace Test.Main
{
    public static class OllamaClient
    {
        private static readonly HttpClient _httpClient = new()
        {
            BaseAddress = new Uri("http://localhost:11434"),
            Timeout = TimeSpan.FromMinutes(5)
        };

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static async Task<string> ProcessTextAsync(string model, string text, CancellationToken cancellationToken = default)
        {
            var request = new OllamaGenerateRequest
            {
                Model = model,
                Prompt = text,
                Stream = false
            };

            using var response = await _httpClient.PostAsJsonAsync("/api/generate", request, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<OllamaGenerateResponse>(cancellationToken: cancellationToken).ConfigureAwait(false);
            return result?.Response ?? string.Empty;
        }
    }
}
