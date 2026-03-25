# DocumentFinder

DocumentFinder is a simple **ASP.NET Core MVC** web app for uploading, organizing, searching, and downloading documents (a “document finder”).

## Features

- **Create**: upload a document + save metadata (Title, Description, Category, Tags)
- **Read**:
  - documents list with **pagination**
  - **search** by keyword (Title/Description)
  - **filter** by Category and “Tag contains”
  - **sort** (Newest/Oldest/Title A–Z/Z–A)
  - document **details** page
- **Update**: edit metadata and **optionally replace** the uploaded file
- **Delete**: **soft delete** (hides from search/list; keeps the record)
- **Download**: download the stored file from the details page

## Tech stack

- ASP.NET Core MVC
- Entity Framework Core + **SQLite** (stores metadata)
- Uploaded files are stored **on disk** under `wwwroot/uploads`

## Project location

- Project file: `DocumentFinder.csproj`
- Default path (this repo): `DocumentFinder/`

## Run in Visual Studio

1. Open Visual Studio
2. **File → Open → Project/Solution**
3. Select `DocumentFinder.csproj`
4. Press **Run** (green play button)

The app will create the SQLite database automatically on first run.

## Run from command line

From the project folder:

```bash
dotnet restore
dotnet run
```

## Where data is stored

- **SQLite database** (metadata): `App_Data/DocumentFinder.db`
- **Uploaded files**: `wwwroot/uploads/`

## Default routes

- Documents list/search: `/Documents`
- Add document: `/Documents/Create`
- Document details: `/Documents/Details/{id}`

## Upload rules

- **Max file size**: 20 MB
- **Allowed extensions**:
  - `.pdf .doc .docx .txt .rtf`
  - `.jpg .jpeg .png .gif`
  - `.xls .xlsx .ppt .pptx`

## Troubleshooting

- **Still seeing the “Welcome” starter page**
  - Stop the app, then **Build → Rebuild Solution**, then Run again.
  - Make sure you are running the `DocumentFinder` project.
- **Port changed**
  - Always use the URL Visual Studio prints when you press Run (the port may change).

## Notes

- Delete is implemented as **soft delete** (`IsDeleted = true`) so documents can be hidden without removing records.
- This is an assignment-friendly implementation (simple SQLite + disk storage). For production, you’d typically add migrations, authentication, logging, and stronger file validation.

