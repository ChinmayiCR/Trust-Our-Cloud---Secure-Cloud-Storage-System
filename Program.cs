using Microsoft.AspNetCore.Http.Features;
using SecureCloudStorage.Models;
using SecureCloudStorage.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 25 * 1024 * 1024;
});

builder.Services.AddSingleton<InMemoryStore>();
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddSingleton<AuthService>();
builder.Services.AddSingleton<EncryptionService>();
builder.Services.AddSingleton<CloudStorageService>();
builder.Services.AddSingleton<FileService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/auth/register", (RegisterRequest request, AuthService authService) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new { message = "Username and password are required." });
    }

    var result = authService.Register(request.Username, request.Password);
    return result.Success
        ? Results.Ok(new AuthResponse(result.Token!, result.User!.Username))
        : Results.BadRequest(new { message = result.Error });
});

app.MapPost("/api/auth/login", (LoginRequest request, AuthService authService) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new { message = "Username and password are required." });
    }

    var result = authService.Login(request.Username, request.Password);
    return result.Success
        ? Results.Ok(new AuthResponse(result.Token!, result.User!.Username))
        : Results.BadRequest(new { message = result.Error });
});

app.MapGet("/api/files", (HttpRequest request, AuthService authService, FileService fileService) =>
{
    var user = GetCurrentUser(request, authService);
    return user is null
        ? Results.Unauthorized()
        : Results.Ok(fileService.ListFilesForUser(user));
});

app.MapPost("/api/files/upload", async (HttpRequest request, AuthService authService, FileService fileService, CancellationToken cancellationToken) =>
{
    var user = GetCurrentUser(request, authService);
    if (user is null)
    {
        return Results.Unauthorized();
    }

    if (!request.HasFormContentType)
    {
        return Results.BadRequest(new { message = "Expected multipart form data." });
    }

    var form = await request.ReadFormAsync(cancellationToken);
    var file = form.Files["file"];
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest(new { message = "Please select a file to upload." });
    }

    try
    {
        var uploadedFile = await fileService.UploadAsync(user, file, cancellationToken);
        return Results.Ok(uploadedFile);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
});

app.MapGet("/api/files/{id:guid}/download", async (Guid id, HttpRequest request, AuthService authService, FileService fileService, CancellationToken cancellationToken) =>
{
    var user = GetCurrentUser(request, authService);
    if (user is null)
    {
        return Results.Unauthorized();
    }

    var fileDownload = await fileService.DownloadAsync(user, id, cancellationToken);
    return fileDownload is null
        ? Results.NotFound(new { message = "File not found or you do not have access." })
        : Results.File(fileDownload.Content, fileDownload.ContentType, fileDownload.FileName);
});

app.MapPost("/api/files/{id:guid}/replace", async (Guid id, HttpRequest request, AuthService authService, FileService fileService, CancellationToken cancellationToken) =>
{
    var user = GetCurrentUser(request, authService);
    if (user is null)
    {
        return Results.Unauthorized();
    }

    if (!request.HasFormContentType)
    {
        return Results.BadRequest(new { message = "Expected multipart form data." });
    }

    var form = await request.ReadFormAsync(cancellationToken);
    var file = form.Files["file"];
    if (file is null || file.Length == 0)
    {
        return Results.BadRequest(new { message = "Please select a replacement file." });
    }

    try
    {
        var result = await fileService.ReplaceAsync(user, id, file, cancellationToken);
        return result is null
            ? Results.NotFound(new { message = "File not found or you do not have edit access." })
            : Results.Ok(result);
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { message = ex.Message });
    }
});

app.MapPost("/api/files/{id:guid}/share", (Guid id, ShareFileRequest request, HttpRequest httpRequest, AuthService authService, FileService fileService) =>
{
    var user = GetCurrentUser(httpRequest, authService);
    if (user is null)
    {
        return Results.Unauthorized();
    }

    var result = fileService.ShareFile(user, id, request.Username, request.CanEdit);
    return result.Success
        ? Results.Ok(new { message = "File shared successfully." })
        : Results.BadRequest(new { message = result.Error });
});

app.MapFallbackToFile("index.html");

app.Run();

static UserAccount? GetCurrentUser(HttpRequest request, AuthService authService)
{
    var header = request.Headers.Authorization.ToString();
    if (string.IsNullOrWhiteSpace(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
    {
        return null;
    }

    return authService.ValidateToken(header["Bearer ".Length..].Trim());
}
