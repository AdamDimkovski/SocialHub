using SocialHub.Infrastructure;
using SocialHub.Api;
using SocialHub.Core;
using SocialHub.Api.Endpoints;
using Scalar.AspNetCore;
using SocialHub.Api.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApi();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddCore();

var app = builder.Build();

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
app.UseAuthorization();

// Rate Limiter
app.UseRateLimiter();

// Adds authentication endpoint
var api = app.MapGroup("/api").RequireRateLimiting(RateLimitPolicies.General);
api.MapAuthEndpoints();
api.MapUserEndpoints();

app.Run();
