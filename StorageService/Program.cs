using StorageService.Services;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5246, listenOptions =>
    {
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
        listenOptions.UseHttps("cert.pfx", "YourPasswordHere");
    });
});
// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddGrpc();
builder.Services.AddGrpcReflection(); // For debugging with tools like grpcurl
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

var app = builder.Build();
app.UseRouting();

app.MapGrpcService<StorageGrpcService>();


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
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.Run();


