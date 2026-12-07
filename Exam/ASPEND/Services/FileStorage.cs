using System.Text.Json;
using ASPEND.Models;

namespace ASPEND.Services;

public sealed class FileStorage
{
    public const long MaxFileSize = 5 * 1024 * 1024;
    // Reserve room for multipart headers and boundaries in addition to the file.
    public const long MaxRequestSize = MaxFileSize + 1024 * 1024;

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".png"] = "image/png",
        [".pdf"] = "application/pdf"
    };

    private readonly string _root;

    public FileStorage(IWebHostEnvironment environment)
    {
        _root = Path.Combine(environment.ContentRootPath, "uploads");
        Directory.CreateDirectory(_root);
    }

    public static bool IsAllowed(string fileName) => ContentTypes.ContainsKey(Path.GetExtension(fileName));

    // Strip both Unix and Windows separators, regardless of the server OS.
    public static string SafeFileName(string fileName) => Path.GetFileName(fileName.Replace('\\', '/'));

    public async Task<UploadedFile> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var metadata = new UploadedFile(Guid.NewGuid(), SafeFileName(file.FileName), file.Length);
        var path = GetPath(metadata);
        var metadataPath = GetMetadataPath(metadata.Id);
        var pendingPath = metadataPath + ".tmp";
        try
        {
            await using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                81920, FileOptions.Asynchronous))
            {
                await file.CopyToAsync(stream, cancellationToken);
            }

            // Publish metadata only after the file has been completely saved.
            await File.WriteAllTextAsync(pendingPath, JsonSerializer.Serialize(metadata), cancellationToken);
            File.Move(pendingPath, metadataPath);
            return metadata;
        }
        catch
        {
            File.Delete(path);
            File.Delete(pendingPath);
            throw;
        }
    }

    public async Task<UploadedFile?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var path = GetMetadataPath(id);
        if (!File.Exists(path)) return null;
        var metadata = JsonSerializer.Deserialize<UploadedFile>(await File.ReadAllTextAsync(path, cancellationToken));
        return metadata is not null && File.Exists(GetPath(metadata)) ? metadata : null;
    }

    public async Task<IReadOnlyList<UploadedFile>> ListAsync(CancellationToken cancellationToken)
    {
        var files = new List<UploadedFile>();
        foreach (var path in Directory.EnumerateFiles(_root, "*.json"))
        {
            if (Guid.TryParse(Path.GetFileNameWithoutExtension(path), out var id)
                && await FindAsync(id, cancellationToken) is { } metadata)
                files.Add(metadata);
        }
        return files.OrderBy(file => file.FileName, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public string GetPath(UploadedFile file) => Path.Combine(_root, $"{file.Id:D}{Path.GetExtension(file.FileName).ToLowerInvariant()}");
    public static string GetContentType(UploadedFile file) => ContentTypes[Path.GetExtension(file.FileName)];
    private string GetMetadataPath(Guid id) => Path.Combine(_root, $"{id:D}.json");
}
