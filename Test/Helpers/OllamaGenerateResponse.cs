using System.Text.Json.Serialization;

namespace Test.Helpers
{
    internal sealed class OllamaGenerateResponse
    {
        [JsonPropertyName("response")]
        public string Response { get; init; } = string.Empty;
    }
}
