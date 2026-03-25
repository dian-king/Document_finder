namespace DocumentFinder.Models;

public class DocumentsIndexViewModel
{
    public List<Document> Documents { get; set; } = new();

    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public int TotalPages { get; set; } = 1;

    public string? Query { get; set; }
    public string? Category { get; set; }
    public string? Tag { get; set; }
    public string? Sort { get; set; }

    public List<string> Categories { get; set; } = new();
}

