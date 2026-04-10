using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace AIWithGroq;

/// <summary>
/// Local vector store backed by SQLite. Stores document chunks with their
/// embeddings and performs cosine-similarity search entirely in-process —
/// no external server required.
/// </summary>
public class SqliteVectorStore : IDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteVectorStore(string dbPath)
    {
        _connection = new SqliteConnection($"Data Source={dbPath}");
        _connection.Open();
    }

    /// <summary>
    /// Creates the documents table if it does not already exist.
    /// </summary>
    public void Initialize()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText =
            """
            CREATE TABLE IF NOT EXISTS documents (
                id        TEXT PRIMARY KEY,
                text      TEXT NOT NULL,
                source    TEXT,
                chunk_idx INTEGER,
                embedding BLOB NOT NULL
            );
            """;
        cmd.ExecuteNonQuery();
        Console.WriteLine("? SQLite vector store ready.");
    }

    /// <summary>
    /// Upserts document chunks with their embeddings into the database.
    /// </summary>
    public void AddDocuments(
        List<string> ids,
        List<float[]> embeddings,
        List<string> documents,
        List<Dictionary<string, object>> metadatas)
    {
        using var transaction = _connection.BeginTransaction();

        for (int i = 0; i < ids.Count; i++)
        {
            using var cmd = _connection.CreateCommand();
            cmd.CommandText =
                """
                INSERT INTO documents (id, text, source, chunk_idx, embedding)
                VALUES ($id, $text, $source, $chunkIdx, $embedding)
                ON CONFLICT(id) DO UPDATE SET
                    text      = excluded.text,
                    source    = excluded.source,
                    chunk_idx = excluded.chunk_idx,
                    embedding = excluded.embedding;
                """;

            var meta = metadatas[i];
            cmd.Parameters.AddWithValue("$id", ids[i]);
            cmd.Parameters.AddWithValue("$text", documents[i]);
            cmd.Parameters.AddWithValue("$source", meta.GetValueOrDefault("source", "")?.ToString() ?? "");
            cmd.Parameters.AddWithValue("$chunkIdx", Convert.ToInt64(meta.GetValueOrDefault("chunk_index", 0)));
            cmd.Parameters.AddWithValue("$embedding", SerializeEmbedding(embeddings[i]));
            cmd.ExecuteNonQuery();
        }

        transaction.Commit();
        Console.WriteLine($"? Stored {ids.Count} chunk(s) in SQLite.");
    }

    /// <summary>
    /// Returns the top-k most similar documents using cosine similarity.
    /// </summary>
    public List<(string Document, Dictionary<string, object> Metadata, double Similarity)> Query(
        float[] queryEmbedding,
        int nResults = 3)
    {
        var allRows = new List<(string Document, Dictionary<string, object> Metadata, double Similarity)>();

        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT id, text, source, chunk_idx, embedding FROM documents;";

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var storedEmbedding = DeserializeEmbedding((byte[])reader["embedding"]);
            var similarity = CosineSimilarity(queryEmbedding, storedEmbedding);

            var metadata = new Dictionary<string, object>
            {
                ["source"] = reader["source"]?.ToString() ?? "",
                ["chunk_index"] = Convert.ToInt32(reader["chunk_idx"])
            };

            allRows.Add((reader["text"].ToString()!, metadata, similarity));
        }

        return allRows
            .OrderByDescending(r => r.Similarity)
            .Take(nResults)
            .ToList();
    }

    /// <summary>
    /// Returns the total number of document chunks stored.
    /// </summary>
    public int Count()
    {
        using var cmd = _connection.CreateCommand();
        cmd.CommandText = "SELECT COUNT(*) FROM documents;";
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Dispose()
    {
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }

    private static double CosineSimilarity(float[] a, float[] b)
    {
        double dot = 0, magA = 0, magB = 0;
        for (int i = 0; i < a.Length; i++)
        {
            dot += a[i] * (double)b[i];
            magA += a[i] * (double)a[i];
            magB += b[i] * (double)b[i];
        }

        if (magA == 0 || magB == 0) return 0;
        return dot / (Math.Sqrt(magA) * Math.Sqrt(magB));
    }

    private static byte[] SerializeEmbedding(float[] embedding)
    {
        var bytes = new byte[embedding.Length * sizeof(float)];
        Buffer.BlockCopy(embedding, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    private static float[] DeserializeEmbedding(byte[] bytes)
    {
        var embedding = new float[bytes.Length / sizeof(float)];
        Buffer.BlockCopy(bytes, 0, embedding, 0, bytes.Length);
        return embedding;
    }
}
