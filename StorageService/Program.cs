using System.Security.Cryptography.Xml;
using StorageService.Services;
using StorageService.Upload.Service;

var builder = WebApplication.CreateBuilder(args);

var certPath = File.Exists("cert.pfx") ? "cert.pfx" : "/app/cert.pfx";

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5246, listenOptions =>
    {
        listenOptions.UseHttps(certPath, "YourPasswordHere");
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
    });
});

// Add services to the container
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection(); // For debugging with tools like grpcurl
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddScoped<ISignatureService, SignatureService>();
builder.Services.AddSingleton<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<IUploadService, UploadService>();
builder.Services.AddSwaggerGen();

// Add health checks
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseHttpsRedirection();
app.UseRouting();

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/storage.Storage"))
    {
        var apiKey = context.Request.Headers["x-api-key"].FirstOrDefault();
        var expectedKey = builder.Configuration["GrpcSettings:ApiKey"];
        
        if (apiKey != expectedKey)
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Unauthorized");
            return;
        }
    }
    
    await next();
});

app.MapGrpcService<StorageGrpcService>();

app.MapHealthChecks("/health");
app.MapControllers();

// Map health check endpoint

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.Run();