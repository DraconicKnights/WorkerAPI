using Microsoft.AspNetCore.HttpOverrides;
using WorkerAPI.Server;

var builder = WebApplication.CreateBuilder(args);

APIBuildCore.Authentication(builder);
APIBuildCore.BuildServices(builder);

var app = builder.Build();

new Core(app.Configuration, app.Services);

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

app.UseCors("AllowAllOrigins");

app.MapControllers();

app.Run();