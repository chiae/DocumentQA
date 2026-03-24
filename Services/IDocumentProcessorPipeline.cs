using DocumentQA.Models;

namespace DocumentQA.Services
{
    public interface IDocumentProcessorPipeline
    {
        Task<DocumentProcessingResult> ProcessAsync(string documentId, string fileName, string checksum, string userId);
    }
}
