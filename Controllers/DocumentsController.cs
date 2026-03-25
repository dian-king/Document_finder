using System.IO;
using DocumentFinder.Data;
using DocumentFinder.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentFinder.Controllers;

public class DocumentsController : Controller
{
    private readonly DocumentDbContext _db;
    private readonly IWebHostEnvironment _env;

    // Keep this small/simple for the assignment. Add/remove extensions as needed.
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".txt", ".rtf",
        ".jpg", ".jpeg", ".png", ".gif",
        ".xls", ".xlsx", ".ppt", ".pptx"
    };

    private const long MaxFileSizeBytes = 20L * 1024L * 1024L; // 20 MB

    public DocumentsController(DocumentDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private string GetUploadDirectory()
    {
        // WebRootPath is normally set (template uses `wwwroot`).
        var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        return Path.Combine(webRoot, "uploads");
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? q,
        string? category,
        string? tag,
        string? sort,
        int page = 1)
    {
        sort ??= "Newest";
        page = Math.Max(1, page);
        var pageSize = 10;

        IQueryable<Document> query = _db.Documents.Where(d => !d.IsDeleted);

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(d =>
                (d.Title != null && d.Title.Contains(q)) ||
                (d.Description != null && d.Description.Contains(q)));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(d => d.Category != null && d.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(tag))
        {
            // Simple metadata search: store tags as "a,b,c" and use string matching.
            query = query.Where(d => d.Tags != null && d.Tags.Contains(tag));
        }

        query = sort switch
        {
            "Oldest" => query.OrderBy(d => d.CreatedAt),
            "TitleAsc" => query.OrderBy(d => d.Title),
            "TitleDesc" => query.OrderByDescending(d => d.Title),
            _ => query.OrderByDescending(d => d.UpdatedAt)
        };

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        if (totalPages == 0) totalPages = 1;
        page = Math.Min(page, totalPages);

        var documents = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var categories = await _db.Documents
            .Where(d => !d.IsDeleted && d.Category != null && d.Category != "")
            .Select(d => d.Category!)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        return View(new DocumentsIndexViewModel
        {
            Documents = documents,
            PageNumber = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            Query = q,
            Category = category,
            Tag = tag,
            Sort = sort,
            Categories = categories
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        if (doc == null) return NotFound();
        return View(doc);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new DocumentFormModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DocumentFormModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.File == null || model.File.Length == 0)
        {
            ModelState.AddModelError(nameof(model.File), "Please upload a document file.");
            return View(model);
        }

        var uploadResult = await SaveFileToDisk(model.File);
        if (uploadResult is null)
        {
            ModelState.AddModelError(nameof(model.File), "Invalid file type or file too large.");
            return View(model);
        }

        var now = DateTime.UtcNow;
        var doc = new Document
        {
            Title = model.Title.Trim(),
            Description = model.Description?.Trim(),
            Category = model.Category?.Trim(),
            Tags = model.Tags?.Trim(),
            OriginalFileName = uploadResult.OriginalFileName,
            StoredFileName = uploadResult.StoredFileName,
            ContentType = uploadResult.ContentType,
            FileSize = uploadResult.FileSize,
            CreatedAt = now,
            UpdatedAt = now,
            IsDeleted = false
        };

        _db.Documents.Add(doc);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = doc.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        if (doc == null) return NotFound();

        return View(new DocumentFormModel
        {
            Id = doc.Id,
            Title = doc.Title,
            Description = doc.Description,
            Category = doc.Category,
            Tags = doc.Tags
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DocumentFormModel model)
    {
        if (model.Id.HasValue && model.Id.Value != id) return BadRequest();

        var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        if (doc == null) return NotFound();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var oldStoredFileName = doc.StoredFileName;

        // Update metadata first; if file validation fails we return the view without saving.
        doc.Title = model.Title.Trim();
        doc.Description = model.Description?.Trim();
        doc.Category = model.Category?.Trim();
        doc.Tags = model.Tags?.Trim();
        doc.UpdatedAt = DateTime.UtcNow;

        // Replace file only if provided.
        if (model.File != null && model.File.Length > 0)
        {
            var uploadResult = await SaveFileToDisk(model.File);
            if (uploadResult is null)
            {
                ModelState.AddModelError(nameof(model.File), "Invalid file type or file too large.");
                return View(model);
            }

            doc.OriginalFileName = uploadResult.OriginalFileName;
            doc.StoredFileName = uploadResult.StoredFileName;
            doc.ContentType = uploadResult.ContentType;
            doc.FileSize = uploadResult.FileSize;

            // Optional cleanup of old file (best effort).
            TryDeletePhysicalFile(oldStoredFileName);
        }

        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id = doc.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        if (doc == null) return NotFound();

        return View(doc);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        if (doc == null) return NotFound();

        doc.IsDeleted = true;
        doc.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Download(int id)
    {
        var doc = await _db.Documents.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        if (doc == null) return NotFound();

        var uploadDir = GetUploadDirectory();
        var filePath = Path.Combine(uploadDir, doc.StoredFileName);

        if (!System.IO.File.Exists(filePath))
        {
            return NotFound("File no longer exists on disk.");
        }

        // Use PhysicalFile to stream from disk.
        return PhysicalFile(filePath, doc.ContentType, doc.OriginalFileName);
    }

    private async Task<UploadResult?> SaveFileToDisk(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return null;
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return null;
        }

        var uploadDir = GetUploadDirectory();
        Directory.CreateDirectory(uploadDir);

        var storedFileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(uploadDir, storedFileName);

        await using (var fs = new FileStream(filePath, FileMode.CreateNew))
        {
            await file.CopyToAsync(fs);
        }

        return new UploadResult(
            OriginalFileName: Path.GetFileName(file.FileName),
            StoredFileName: storedFileName,
            ContentType: file.ContentType ?? "application/octet-stream",
            FileSize: file.Length);
    }

    private void TryDeletePhysicalFile(string storedFileName)
    {
        try
        {
            var uploadDir = GetUploadDirectory();
            var filePath = Path.Combine(uploadDir, storedFileName);
            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }
        catch
        {
            // Best-effort cleanup only.
        }
    }

    private record UploadResult(string OriginalFileName, string StoredFileName, string ContentType, long FileSize);
}

