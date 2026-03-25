using System.IO;
using Microsoft.AspNetCore.Routing;
using DocumentFinder.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// SQLite connection for document metadata; the uploaded files are stored on disk.
var configuredConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(configuredConnectionString))
{
    var dbPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "DocumentFinder.db");
    Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
    configuredConnectionString = $"Data Source={dbPath}";
}

builder.Services.AddDbContext<DocumentDbContext>(options =>
    options.UseSqlite(configuredConnectionString));

var app = builder.Build();

// Ensure database exists (for demo/assignment simplicity).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<DocumentDbContext>();
    db.Database.EnsureCreated();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// Debug aid: verify MVC endpoints are registered (remove later if not needed).
app.MapGet("/debug/endpoints", () =>
{
    var dataSource = app.Services.GetRequiredService<EndpointDataSource>();
    return dataSource.Endpoints
        .Select(e =>
        {
            var route = e is RouteEndpoint re ? re.RoutePattern.RawText : null;
            return new
            {
                DisplayName = e.DisplayName,
                Route = route
            };
        })
        .OrderBy(x => x.Route)
        .ToList();
});

app.Run();
