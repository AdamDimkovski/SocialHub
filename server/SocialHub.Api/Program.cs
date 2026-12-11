using SocialHub.Infrastructure;
using SocialHub.Api;
using SocialHub.Core;
using SocialHub.Api.Endpoints;
using Scalar.AspNetCore;
using SocialHub.Api.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApi();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCore();

// ENABLES FOREWARD HEADING LETSGOOO
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    
    var knownNetwork = builder.Configuration["ForwardedHeaders:KnownNetwork"];
    if (!string.IsNullOrWhiteSpace(knownNetwork))
    {
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(knownNetwork));
    }
    
});

var app = builder.Build();

app.UseForwardedHeaders();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

// Set up for JWT Service
app.UseAuthentication();

// Rate Limiter
app.UseRateLimiter();

app.UseAuthorization();

// Adds authentication endpoint
var api = app.MapGroup("/api").RequireRateLimiting(RateLimitPolicies.General);
api.MapAuthEndpoints();
api.MapUserEndpoints();

app.Run();

public partial class Program { }
