using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AuthDb>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("pg")));

builder.Services.AddIdentityCore<AppUser>()
    .AddEntityFrameworkStores<AuthDb>()
    .AddSignInManager();

builder.Services.AddAuthentication()
    .AddJwtBearer("jwt", o =>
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
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
// Create the database if missing (demo)
// Use EnsureCreated for no-migrations setup. Switch to Migrate() once you add migrations.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AuthDb>();
    db.Database.EnsureCreated();
}

app.UseSwagger(); app.UseSwaggerUI();
app.UseAuthentication(); app.UseAuthorization();

app.MapPost("/auth/register", async (UserManager<AppUser> users, string user, string pass) =>
{
    var u = new AppUser{ UserName = user, Email = $"{user}@example.com" };
    var res = await users.CreateAsync(u, pass);
    return res.Succeeded ? Results.Ok() : Results.BadRequest(res.Errors);
});

app.MapPost("/auth/login", async (SignInManager<AppUser> signIn, UserManager<AppUser> users, string user, string pass) =>
{
    var u = await users.FindByNameAsync(user);
    if (u is null) return Results.Unauthorized();
    var check = await signIn.CheckPasswordSignInAsync(u, pass, false);
    if (!check.Succeeded) return Results.Unauthorized();

    var token = new JwtSecurityToken(
        issuer: "shoplite-identity",
        audience: "shoplite",
        expires: DateTime.UtcNow.AddHours(2),
        signingCredentials: new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(app.Configuration["Jwt:Key"] ?? "dev-key")), SecurityAlgorithms.HmacSha256));
    return Results.Ok(new { token = new JwtSecurityTokenHandler().WriteToken(token) });
});

app.Run();

public class AppUser : IdentityUser {}
public class AuthDb(DbContextOptions<AuthDb> opts) : DbContext(opts)
{
    public DbSet<AppUser> Users => Set<AppUser>();
}
