using ContextReloaded.Persistence.Entities;
using ContextReloaded.Services.Helpers;
using Microsoft.Extensions.AI;
using Microsoft.SemanticKernel;
using MongoDB.Driver;

namespace ContextReloaded.Services;

public class RagServices(Kernel _kernel, IMongoDatabase _database)
{
    public async Task<string> ChatAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        // 1. Embed the current question
        var embedder = _kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
        var questionEmbedding = await embedder.GenerateAsync(request.Question, cancellationToken: cancellationToken);

        // 2. Search MongoDB
        var collection = _database.GetCollection<VectorDocument>("Vectors");
        var allDocs = await collection.Find(_ => true).ToListAsync(cancellationToken);

        var topDocs = allDocs
            .Select(d => new
            {
                Doc = d,
                Score = Helper.CosineSimilarity(questionEmbedding.Vector.ToArray(), d.Embedding)
            })
            .OrderByDescending(x => x.Score)
            //.Take(3)
            .Select(x => x.Doc)
            .ToList();

        var context = string.Join("\n\n---\n\n", topDocs.Select(d => d.Text));

        var historyText = string.Join("\n", request.History.Select(h =>
            $"{h.Role}: {h.Content}"));

        // 4. Full prompt with history + RAG context
        var prompt = $"""
            You are a helpful assistant. Use the context below to answer.
            If the answer isn't in the context, say "I don't know."

            Context from files:
            {context}

            Conversation history:
            {historyText}

            user: {request.Question}
            assistant:
            """;

        var result = await _kernel.InvokePromptAsync(prompt, cancellationToken: cancellationToken);
        return result.ToString();
    }
}
