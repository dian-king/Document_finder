using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace DocumentFinder.Models;

public class DocumentFormModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    // Comma-separated tags, e.g. "invoice,finance,tax"
    [StringLength(500)]
    public string? Tags { get; set; }

    // Create: required. Edit: optional (only replace file if provided).
    public IFormFile? File { get; set; }
}

