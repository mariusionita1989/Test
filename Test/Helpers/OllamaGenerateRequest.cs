using System.Text.Json.Serialization;

namespace Test.Helpers
{
    internal sealed class OllamaGenerateRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; init; } = default!;

        [JsonPropertyName("prompt")]
        public string Prompt { get; init; } = default!;

        [JsonPropertyName("stream")]
        public bool Stream { get; init; } = false;
    }
}
