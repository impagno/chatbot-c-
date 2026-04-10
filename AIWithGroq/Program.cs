using GroqApiLibrary;
using System.Text.Json;
using System.Text.Json.Nodes;

string json = await File.ReadAllTextAsync("appsettings.json");
var config = JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;
var apiKey = config["GROQ_API_KEY"];
string answer;
GroqApiClient groqApi = new (apiKey);

do
{
    Console.WriteLine("Ask a question (type 'exit' to quit):");
    answer = Console.ReadLine()!;
    if (string.IsNullOrWhiteSpace(answer))
    {
        Console.WriteLine("Please enter a valid question.\n");
        continue;
    }

    if (answer.Equals("exit", StringComparison.OrdinalIgnoreCase))
        break;

    Console.WriteLine();

    var messages = new JsonArray
    {
        new JsonObject { ["role"] = "user", ["content"] = answer }
    };

    var request = new JsonObject
    {
        ["model"] = GroqModels.Llama33_70B,
        ["messages"] = messages
    };

    var result = await groqApi.CreateChatCompletionAsync(request);
    if (result == null)
    {
        Console.WriteLine("Sorry, I cannot answer that right now.");
    }
    else
    {
        Console.WriteLine(result["choices"]?[0]?["message"]?["content"]);
    }
    Console.WriteLine();
} while (true);

//    // ── RAG: Retrieve relevant context ──────────────────────────────────
//    string contextBlock = string.Empty;
//    try
//    {
//        var queryEmbedding = await embeddingClient.GetEmbeddingAsync(answer);
//        var results = vectorStore.Query(queryEmbedding, nResults: 3);

//        if (results.Count > 0)
//        {
//            var contextParts = results.Select((r, i) =>
//            {
//                var source = r.Metadata.GetValueOrDefault("source", "unknown");
//                return $"[Source: {source}]\n{r.Document}";
//            });
//            contextBlock = string.Join("\n\n---\n\n", contextParts);
//            Console.WriteLine($"📄 Retrieved {results.Count} relevant chunk(s) from SQLite.\n");
//        }
//        else
//        {
//            Console.WriteLine("ℹ️  No relevant documents found. Answering from general knowledge.\n");
//        }
//    }
//    catch (Exception ex)
//    {
//        Console.WriteLine($"⚠️  Could not retrieve context: {ex.Message}\n");
//    }

//    // ── Build prompt with context ───────────────────────────────────────
//    var messages = new JsonArray
//    {
//        new JsonObject { ["role"] = "system", ["content"] = systemPrompt }
//    };

//    if (!string.IsNullOrEmpty(contextBlock))
//    {
//        messages.Add(new JsonObject
//        {
//            ["role"] = "system",
//            ["content"] = $"Relevant context from documents:\n\n{contextBlock}"
//        });
//    }

//    messages.Add(new JsonObject { ["role"] = "user", ["content"] = answer });

//    var request = new JsonObject
//    {
//        ["model"] = GroqModels.Llama33_70B,
//        ["messages"] = messages
//    };

//    var result = await groqApi.CreateChatCompletionAsync(request);
//    if (result == null)
//    {
//        Console.WriteLine("Sorry, I cannot answer that right now.");
//    }
//    else
//    {
//        Console.WriteLine(result["choices"]?[0]?["message"]?["content"]);
//    }
//    Console.WriteLine();
//}
//while (true);

//using AIWithGroq;
//using GroqApiLibrary;
//using System.Text.Json;
//using System.Text.Json.Nodes;

//// ── Configuration ──────────────────────────────────────────────────────────
//string json = await File.ReadAllTextAsync("appsettings.json");
//var config = JsonSerializer.Deserialize<Dictionary<string, string>>(json)!;
//var apiKey = config["GROQ_API_KEY"];
//var documentsPath = config.GetValueOrDefault("DOCUMENTS_PATH", Path.Combine(AppContext.BaseDirectory, "Documents"));
//var dbPath = config.GetValueOrDefault("SQLITE_DB_PATH", "vectors.db");

//// ── Initialize clients ─────────────────────────────────────────────────────
//var groqApi = new GroqApiClient(apiKey);
//var embeddingClient = new GroqEmbeddingClient(apiKey);
//using var vectorStore = new SqliteVectorStore(dbPath);

//Console.WriteLine("🔧 Initializing RAG pipeline...\n");

//// ── Step 1: Initialize SQLite ──────────────────────────────────────────────
//vectorStore.Initialize();

//// ── Step 2: Extract text from PDFs ─────────────────────────────────────────
//var chunks = PdfTextExtractor.ExtractChunksFromDirectory(documentsPath);

//if (chunks.Count > 0)
//{
//    Console.WriteLine($"\n📊 Generating embeddings for {chunks.Count} chunk(s) via Groq API...");

//    var texts = chunks.Select(c => c.Text).ToList();
//    var metadatas = chunks.Select(c => c.Metadata).ToList();
//    var ids = chunks.Select((_, i) => $"chunk_{i}").ToList();

//    try
//    {
//        var embeddings = await embeddingClient.GetEmbeddingsAsync(texts);
//        vectorStore.AddDocuments(ids, embeddings, texts, metadatas);
//    }
//    catch (Exception ex)
//    {
//        Console.WriteLine($"❌ Error generating embeddings: {ex.Message}");
//        return;
//    }
//}

//var totalDocs = vectorStore.Count();
//Console.WriteLine($"\n📚 SQLite contains {totalDocs} document chunk(s) total.");
//Console.WriteLine("═══════════════════════════════════════════════════════════\n");

//// ── Step 3: Interactive Q&A with RAG ───────────────────────────────────────
//const string systemPrompt =
//    """
//    You are a helpful assistant. Use the provided context documents to answer the user's question accurately.
//    If the context does not contain enough information, say so clearly and try to answer based on your general knowledge.
//    Always cite the source document when using information from the context.
//    """;

//string answer;
//do
//{
//    Console.WriteLine("Ask a question (type 'exit' to quit):");
//    answer = Console.ReadLine()!;
//    if (string.IsNullOrWhiteSpace(answer))
//    {
//        Console.WriteLine("Please enter a valid question.\n");
//        continue;
//    }

//    if (answer.Equals("exit", StringComparison.OrdinalIgnoreCase))
//        break;

//    Console.WriteLine();

//    // ── RAG: Retrieve relevant context ──────────────────────────────────
//    string contextBlock = string.Empty;
//    try
//    {
//        var queryEmbedding = await embeddingClient.GetEmbeddingAsync(answer);
//        var results = vectorStore.Query(queryEmbedding, nResults: 3);

//        if (results.Count > 0)
//        {
//            var contextParts = results.Select((r, i) =>
//            {
//                var source = r.Metadata.GetValueOrDefault("source", "unknown");
//                return $"[Source: {source}]\n{r.Document}";
//            });
//            contextBlock = string.Join("\n\n---\n\n", contextParts);
//            Console.WriteLine($"📄 Retrieved {results.Count} relevant chunk(s) from SQLite.\n");
//        }
//        else
//        {
//            Console.WriteLine("ℹ️  No relevant documents found. Answering from general knowledge.\n");
//        }
//    }
//    catch (Exception ex)
//    {
//        Console.WriteLine($"⚠️  Could not retrieve context: {ex.Message}\n");
//    }

//    // ── Build prompt with context ───────────────────────────────────────
//    var messages = new JsonArray
//    {
//        new JsonObject { ["role"] = "system", ["content"] = systemPrompt }
//    };

//    if (!string.IsNullOrEmpty(contextBlock))
//    {
//        messages.Add(new JsonObject
//        {
//            ["role"] = "system",
//            ["content"] = $"Relevant context from documents:\n\n{contextBlock}"
//        });
//    }

//    messages.Add(new JsonObject { ["role"] = "user", ["content"] = answer });

//    var request = new JsonObject
//    {
//        ["model"] = GroqModels.Llama33_70B,
//        ["messages"] = messages
//    };

//    var result = await groqApi.CreateChatCompletionAsync(request);
//    if (result == null)
//    {
//        Console.WriteLine("Sorry, I cannot answer that right now.");
//    }
//    else
//    {
//        Console.WriteLine(result["choices"]?[0]?["message"]?["content"]);
//    }
//    Console.WriteLine();
//}
//while (true);