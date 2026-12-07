using ASPEND.Models;
using ASPEND.Services;
using Microsoft.AspNetCore.Mvc;

namespace ASPEND.Controllers;

[ApiController]
[Route("api/files")]
public sealed class FilesController(FileStorage storage) : ControllerBase
{
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(FileStorage.MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = FileStorage.MaxRequestSize)]
    public async Task<ActionResult<UploadedFile>> Upload([FromForm] IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null) return BadRequest(new { error = "Передайте файл в поле file." });
        if (file.Length > FileStorage.MaxFileSize)
            return BadRequest(new { error = "Максимальный размер файла — 5 МБ." });
        if (!FileStorage.IsAllowed(FileStorage.SafeFileName(file.FileName)))
            return BadRequest(new { error = "Разрешены только файлы .jpg, .png и .pdf." });

        var uploaded = await storage.SaveAsync(file, cancellationToken);
        return CreatedAtAction(nameof(Download), new { id = uploaded.Id }, uploaded);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UploadedFile>>> List(CancellationToken cancellationToken) =>
        Ok(await storage.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Download(Guid id, CancellationToken cancellationToken)
    {
        var file = await storage.FindAsync(id, cancellationToken);
        if (file is null) return NotFound(new { error = "Файл не найден." });
        return PhysicalFile(storage.GetPath(file), FileStorage.GetContentType(file), file.FileName);
    }
}
