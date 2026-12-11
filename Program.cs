// Event gate check. Sends a document photo to the document service on port 8082.
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var web = new PhysicalFileProvider(Path.Combine(app.Environment.ContentRootPath, "frontend"));
app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = web });
app.UseStaticFiles(new StaticFileOptions { FileProvider = web });

var http = new HttpClient
{
    BaseAddress = new Uri(builder.Configuration["SdkService:BaseUrl"] ?? "http://127.0.0.1:8082")
};

app.MapPost("/api/verify", async (IFormFile image) =>
{
    using var buffer = new MemoryStream();
    await image.CopyToAsync(buffer);

    var payload = new
    {
        images = new[] { new { image = Convert.ToBase64String(buffer.ToArray()) } },
        options = new { },
    };

    using var resp = await http.PostAsJsonAsync("/api/v1/documents/process", payload);
    var body = await resp.Content.ReadFromJsonAsync<JsonElement>();
    var code = body.GetProperty("errorCode").GetInt32();
    return Results.Ok(new { passed = code == 0, errorCode = code });
});

app.Run();
