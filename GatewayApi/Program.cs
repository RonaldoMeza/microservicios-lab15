using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Middleware;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("ocelot.json", optional: false, reloadOnChange: true);
builder.Configuration.AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
// Cargar de nuevo las variables permite sobreescribir ocelot.json en Render.
builder.Configuration.AddEnvironmentVariables();
foreach (var route in builder.Configuration.GetSection("Routes").GetChildren())
{
    var catalogo = route["DownstreamPathTemplate"]?.StartsWith("/api/servicios") == true;
    var destino = builder.Configuration[catalogo ? "Downstream:ServiciosUrl" : "Downstream:VeterinariaUrl"];
    if (string.IsNullOrWhiteSpace(destino)) continue;
    if (!Uri.TryCreate(destino, UriKind.Absolute, out var uri) || uri.Scheme != "https" || uri.AbsolutePath != "/")
        throw new InvalidOperationException("Downstream debe ser una URL HTTPS base, sin ruta.");
    route["DownstreamScheme"] = uri.Scheme;
    route["DownstreamHostAndPorts:0:Host"] = uri.Host;
    route["DownstreamHostAndPorts:0:Port"] = uri.Port.ToString();
}
var jwt = builder.Configuration.GetSection("Jwt");
var clave = jwt["Clave"];
if (string.IsNullOrWhiteSpace(clave) || clave.Length < 32)
    throw new InvalidOperationException("Configure Jwt:Clave en User Secrets (mínimo 32 caracteres).");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwt["Emisor"],
        ValidateAudience = true, ValidAudience = jwt["Audiencia"],
        ValidateLifetime = true, ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave)),
        ClockSkew = TimeSpan.Zero
    });
builder.Services.AddAuthorization();
builder.Services.AddOcelot();
var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
await app.UseOcelot();
app.Run();

