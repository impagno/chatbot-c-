using UglyToad.PdfPig;

namespace AIWithGroq;

/// <summary>
/// Extracts text from PDF files and splits into chunks suitable for embedding.
/// </summary>
public static class PdfTextExtractor
{
    private const int ChunkSize = 500;
    private const int ChunkOverlap = 100;

    /// <summary>
    /// Extracts all text from a PDF file and splits it into overlapping chunks.
    /// Returns a list of (chunkText, metadata) tuples.
    /// </summary>
    public static List<(string Text, Dictionary<string, object> Metadata)> ExtractChunks(string pdfPath)
    {
        var chunks = new List<(string Text, Dictionary<string, object> Metadata)>();
        var fileName = Path.GetFileName(pdfPath);

        using var document = PdfDocument.Open(pdfPath);
        var fullText = string.Empty;

        foreach (var page in document.GetPages())
        {
            var pageText = page.Text;
            if (!string.IsNullOrWhiteSpace(pageText))
            {
                fullText += pageText + "\n";
            }
        }

        if (string.IsNullOrWhiteSpace(fullText))
        {
            Console.WriteLine($"  ? No text found in '{fileName}'. The PDF may contain only images.");
            return chunks;
        }

        // Split into overlapping chunks
        int index = 0;
        int chunkIdx = 0;
        while (index < fullText.Length)
        {
            int length = Math.Min(ChunkSize, fullText.Length - index);
            var chunkText = fullText.Substring(index, length).Trim();

            if (!string.IsNullOrWhiteSpace(chunkText))
            {
                var metadata = new Dictionary<string, object>
                {
                    ["source"] = fileName,
                    ["chunk_index"] = chunkIdx
                };
                chunks.Add((chunkText, metadata));
                chunkIdx++;
            }

            index += ChunkSize - ChunkOverlap;
        }

        Console.WriteLine($"  ?? '{fileName}': {document.NumberOfPages} page(s), {chunks.Count} chunk(s)");
        return chunks;
    }

    /// <summary>
    /// Extracts chunks from all PDF files in a directory.
    /// </summary>
    public static List<(string Text, Dictionary<string, object> Metadata)> ExtractChunksFromDirectory(string directoryPath)
    {
        var allChunks = new List<(string Text, Dictionary<string, object> Metadata)>();

        if (!Directory.Exists(directoryPath))
        {
            Console.WriteLine($"Directory '{directoryPath}' not found. Creating it...");
            Directory.CreateDirectory(directoryPath);
            return allChunks;
        }

        var pdfFiles = Directory.GetFiles(directoryPath, "*.pdf");
        if (pdfFiles.Length == 0)
        {
            Console.WriteLine("No PDF files found in the Documents folder.");
            return allChunks;
        }

        Console.WriteLine($"Found {pdfFiles.Length} PDF file(s):");
        foreach (var pdfFile in pdfFiles)
        {
            allChunks.AddRange(ExtractChunks(pdfFile));
        }

        return allChunks;
    }
}
