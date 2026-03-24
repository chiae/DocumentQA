using DocumentQA.Models;
using OpenAI;
using OpenAI.Embeddings;
using static System.Net.Mime.MediaTypeNames;

namespace DocumentQA.Services
{
    public class OpenAIEmbeddingService : IEmbeddingService
    {
        private readonly OpenAIClient _client;
        private readonly string _model;

        public OpenAIEmbeddingService(IConfiguration config)
        {
            var apiKey = config["OpenAI:ApiKey"];
            _model = config["OpenAI:EmbeddingModel"] ?? "text-embedding-3-small";

            _client = new OpenAIClient(apiKey);
        }

        public async Task<float[]> GenerateEmbeddingAsync(string text)
        {
            var response = await _client.GetEmbeddingClient(_model).GenerateEmbeddingsAsync([text]);

            return response.Value[0].ToFloats().ToArray();

        }

        public async Task<List<ChunkEntity>> EmbedChunksAsync(List<TextChunk> chunks)
        {
            var client = _client.GetEmbeddingClient(_model);

            // Batch request
            var response = await client.GenerateEmbeddingsAsync(
                chunks.Select(c => c.Text).ToArray()
            );

            var list = new List<ChunkEntity>(chunks.Count);

            for (int i = 0; i < chunks.Count; i++)
            {
                list.Add(new ChunkEntity
                {
                    DocumentId = chunks[i].DocumentId,
                    Index = chunks[i].Index,
                    Text = chunks[i].Text,
                    Embedding = response.Value[i].ToFloats().ToArray()
                });
            }

            return list;
        }
    }
}