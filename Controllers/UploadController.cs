using DocumentQA.Data;
using DocumentQA.Models;
using DocumentQA.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Security.Claims;
using UglyToad.PdfPig;

namespace DocumentQA.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UploadController : ControllerBase
    {
        private readonly IPdfTextExtractor _extractor;
        private readonly ITextChunker _chunker;
        private readonly IEmbeddingService _embeddingService;
        private readonly IChunkStore _chunkStore;
        private readonly ILlmService _llm;
        private readonly VectorDbContext _db;
        private readonly IFileStorage _fileStore;
        private readonly IDocumentProcessorPipeline _docProcessor;
        private readonly IFileHashService _fileHashService;

        public UploadController(
            IPdfTextExtractor extractor,
            ITextChunker chunker,
            IEmbeddingService embeddingService,
            IChunkStore chunkStore,
            ILlmService llm,
            IFileStorage fileStore,
            IDocumentProcessorPipeline docProcessor,
            IFileHashService fileHashService,
            VectorDbContext db)
        {
            _extractor = extractor;
            _chunker = chunker;
            _embeddingService = embeddingService;
            _chunkStore = chunkStore;
            _llm = llm;
            _fileStore = fileStore;
            _docProcessor = docProcessor;
            _fileHashService = fileHashService;
            _db = db;
        }

        [HttpPost]
        [RequestSizeLimit(50_000_000)]
        public async Task<IActionResult> UploadPdf(List<IFormFile> files)
        {
            if (files == null || files.Count == 0)
                return BadRequest("No files uploaded.");

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var documentIds = new List<string>();

            foreach (var file in files)
            {
                // Validate PDF
                if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    continue; // Skip non-PDFs silently (or return BadRequest if you prefer)

                if (file.Length == 0)
                    continue;

                // Compute checksum
                using var memory = new MemoryStream();
                await file.CopyToAsync(memory);
                memory.Position = 0;

                var checksum = _fileHashService.ComputeSha256(memory);

                // Duplicate by checksum
                if (_db.Documents.Any(d => d.Checksum == checksum))
                    continue;

                // Duplicate by filename
                if (_db.Documents.Any(d => d.FileName == file.FileName))
                    continue;

                // Create new document ID
                var documentId = Guid.NewGuid().ToString("N");

                // Save file to storage
                memory.Position = 0;
                await _fileStore.SaveAsync(documentId, memory);

                // Process document
                await _docProcessor.ProcessAsync(documentId, file.FileName, checksum, userId);

                documentIds.Add(documentId);
            }

            if (documentIds.Count == 0)
                return BadRequest("No valid PDF files were uploaded.");

            return Ok(new
            {
                message = "Files processed successfully",
                documentIds
            });
        }
    }
    }