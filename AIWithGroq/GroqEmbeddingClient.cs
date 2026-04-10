using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AIWithGroq;

/// <summary>
/// Client to call the Groq Embeddings API directly via HTTP.
/// Uses the OpenAI-compatible endpoint: POST /openai/v1/embeddings
/// </summary>
public class GroqEmbeddingClient
{
    private readonly HttpClient _httpClient;
    private const string EmbeddingsUrl = "https://api.groq.com/openai/v1/embeddings";
    private const string DefaultModel = "nomic-embed-text-v1_5";

    public GroqEmbeddingClient(string apiKey)
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    /// <summary>
    /// Generates embeddings for a list of text inputs using the Groq API.
    /// Splits into batches to respect API limits.
    /// </summary>
    public async Task<List<float[]>> GetEmbeddingsAsync(List<string> texts)
    {
        const int batchSize = 20;
        var allEmbeddings = new List<float[]>();

        for (int i = 0; i < texts.Count; i += batchSize)
        {
            var batch = texts.Skip(i).Take(batchSize).ToList();
            var batchEmbeddings = await GetEmbeddingsBatchAsync(batch);
            allEmbeddings.AddRange(batchEmbeddings);

            if (i + batchSize < texts.Count)
            {
                await Task.Delay(500); // rate limit
            }
        }

        return allEmbeddings;
    }

    /// <summary>
    /// Generates an embedding for a single text input.
    /// </summary>
    public async Task<float[]> GetEmbeddingAsync(string text)
    {
        var result = await GetEmbeddingsBatchAsync([text]);
        return result[0];
    }

    private async Task<List<float[]>> GetEmbeddingsBatchAsync(List<string> texts)
    {
        var requestBody = new JsonObject
        {
            ["model"] = "llama-3.3-70b-versatile",
            ["input"] = new JsonArray(texts.Select(t => (JsonNode)JsonValue.Create(t)!).ToArray())
        };

        var content = new StringContent(requestBody.ToJsonString(), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync(EmbeddingsUrl, content);

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Groq Embeddings API error ({response.StatusCode}): {error}");
        }

        var json = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);

        var embeddings = new List<float[]>();
        foreach (var item in doc.RootElement.GetProperty("data").EnumerateArray())
        {
            var embedding = item.GetProperty("embedding")
                .EnumerateArray()
                .Select(e => e.GetSingle())
                .ToArray();
            embeddings.Add(embedding);
        }

        return embeddings;
    }
}
