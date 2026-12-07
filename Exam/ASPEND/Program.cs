using ASPEND.Services;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton<FileStorage>();
builder.Services.Configure<FormOptions>(options =>
    options.MultipartBodyLengthLimit = FileStorage.MaxRequestSize);

var app = builder.Build();

// Kestrel and the multipart parser can reject a request before the action runs.
// The assignment requires HTTP 400 for oversized uploads, including these cases.
app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    try
    {
        await next(context);
    }
    catch (BadHttpRequestException exception) when
        (exception.StatusCode == StatusCodes.Status413PayloadTooLarge && !context.Response.HasStarted)
    {
        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new { error = "Максимальный размер файла — 5 МБ." });
    }
});

app.UseDefaultFiles();
app.UseStaticFiles();
app.MapControllers();
app.Run();
