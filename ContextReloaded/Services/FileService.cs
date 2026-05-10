using System.Text;
using ContextReloaded.Persistence.Entities;
using ContextReloaded.Services.Helpers;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Text;
using MongoDB.Driver;
using UglyToad.PdfPig;

namespace ContextReloaded.Services;

public class FileService(Kernel kernel, IMongoDatabase database)
{
    private readonly IMongoCollection<VectorDocument> _collection = database.GetCollection<VectorDocument>("Vectors");
    private readonly Kernel _kernel = kernel;

    // Main method: upload file => extract text => chunk => embed => save
    public async Task HandleFileAsync(IFormFile file, CancellationToken cancellationToken)
    {
        string text = await ExtractTextAsync(file, cancellationToken);

        var chunks = ChunkText(text);

        for (int i = 0; i < chunks.Count; i++)
        {
            var chunk = chunks[i];
            var embedding = await GetEmbeddingAsync(chunk, cancellationToken);
            await SaveAsync(chunk, embedding, file.FileName, cancellationToken);

            Console.WriteLine($"Saved chunk {i + 1} of {chunks.Count}");
        }
    }

    private async Task<string> ExtractTextAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file.FileName).ToLower();

        return extension switch
        {
            ".pdf" => await ExtractPdfTextAsync(file, cancellationToken),
            ".docx" => ExtractDocxText(file),
            _ => await ReadTextFileAsync(file, cancellationToken)
        };
    }

    private async Task<string> ExtractPdfTextAsync(IFormFile file, CancellationToken cancellationToken)
    {
        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream, cancellationToken);
        memoryStream.Position = 0;

        var textBuilder = new StringBuilder();

        using (var document = PdfDocument.Open(memoryStream))
        {
            foreach (var page in document.GetPages())
            {
                textBuilder.AppendLine(page.Text);
            }
        }

        return textBuilder.ToString();
    }

    private async Task<string> ReadTextFileAsync(IFormFile file, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(file.OpenReadStream());
        return await reader.ReadToEndAsync(cancellationToken);
    }

    private string ExtractDocxText(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        using var doc = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Open(stream, false);

        var body = doc.MainDocumentPart?.Document?.Body;
        return body?.InnerText ?? string.Empty;
    }

    private List<string> ChunkText(string text)
    {
#pragma warning disable SKEXP0050
        var lines = TextChunker.SplitPlainTextLines(text, maxTokensPerLine: 100);
        var paragraphs = TextChunker.SplitPlainTextParagraphs(lines, maxTokensPerParagraph: 500);
#pragma warning restore SKEXP0050

        return paragraphs.ToList();
    }

    // Get embedding from OpenAI
    public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken)
    {
        var embeddingService = _kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
        var result = await embeddingService.GenerateAsync(text, cancellationToken: cancellationToken);
        return result.Vector.ToArray();
    }

    // Save to MongoDB
    public async Task SaveAsync(string text, float[] embedding, string fileName, CancellationToken cancellationToken)
    {
        var document = new VectorDocument
        {
            Text = text,
            Embedding = embedding,
            FileName = fileName
        };

        await _collection.InsertOneAsync(document, null, cancellationToken);
    }

    // Search: find similar documents
    public async Task<List<VectorDocument>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        var queryEmbedding = await GetEmbeddingAsync(query, cancellationToken);
        var allDocs = await _collection.Find(_ => true).ToListAsync(cancellationToken);

        return allDocs
            .Select(d => new { Doc = d, Score = Helper.CosineSimilarity(queryEmbedding, d.Embedding) })
            .OrderByDescending(x => x.Score)
            .Take(3)
            .Select(x => x.Doc)
            .ToList();
    }
}
