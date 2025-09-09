using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Yarp.ReverseProxy;
using Yarp.ReverseProxy.Configuration;

var builder = WebApplication.CreateBuilder(args);

// JWT Auth
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new()
        {
            ValidIssuer = "shoplite-identity",
            ValidAudience = "shoplite",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"] ?? "dev-key"))
        };
    });
builder.Services.AddAuthorization();

// Upstream service addresses (override via env in Docker)
var catalogAddr  = builder.Configuration["Upstream:Catalog"]  ?? "http://localhost:5001/";
var ordersAddr   = builder.Configuration["Upstream:Orders"]   ?? "http://localhost:5002/";
var identityAddr = builder.Configuration["Upstream:Identity"] ?? "http://localhost:5003/";

// YARP routes + clusters
// Routes + clusters with PathRemovePrefix
var routes = new[]
{
    new RouteConfig
    {
        RouteId = "identity",
        ClusterId = "identity",
        Match = new RouteMatch { Path = "/api/identity/{**catch-all}" },
        Transforms = new[]
        {
            new Dictionary<string, string> { ["PathRemovePrefix"] = "/api/identity" }
        }
    },
    new RouteConfig
    {
        RouteId = "catalog",
        ClusterId = "catalog",
        Match = new RouteMatch { Path = "/api/catalog/{**catch-all}" },
        Transforms = new[]
        {
            new Dictionary<string, string> { ["PathRemovePrefix"] = "/api/catalog" }
        }
    },
    new RouteConfig
    {
        RouteId = "orders",
        ClusterId = "orders",
        Match = new RouteMatch { Path = "/api/orders/{**catch-all}" },
        Transforms = new[]
        {
            new Dictionary<string, string> { ["PathRemovePrefix"] = "/api/orders" }
        }
    }
};

var clusters = new[]
{
    new ClusterConfig
    {
        ClusterId = "identity",
        Destinations = new Dictionary<string, DestinationConfig> {
            ["d1"] = new DestinationConfig { Address = identityAddr }
        }
    },
    new ClusterConfig
    {
        ClusterId = "catalog",
        Destinations = new Dictionary<string, DestinationConfig> {
            ["d1"] = new DestinationConfig { Address = catalogAddr }
        }
    },
    new ClusterConfig
    {
        ClusterId = "orders",
        Destinations = new Dictionary<string, DestinationConfig> {
            ["d1"] = new DestinationConfig { Address = ordersAddr }
        }
    }
};

builder.Services.AddReverseProxy().LoadFromMemory(routes, clusters);

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Require JWT for everything under /api except /api/identity/*
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Path.StartsWithSegments("/api/identity"))
    {
        await next();
        return;
    }
    if (!(ctx.User?.Identity?.IsAuthenticated ?? false))
    {
        ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }
    await next();
});

app.MapReverseProxy();

app.Run();
