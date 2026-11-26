using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ServiciosVeterinariosApi.Models;

var builder = WebApplication.CreateBuilder(args);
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

var servicios = new List<ServicioVeterinario>
{
    new(1, "Consulta general", 50m),
    new(2, "Vacunación", 80m),
    new(3, "Desparasitación", 35m)
};
var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/api/servicios", () => Results.Ok(servicios)).RequireAuthorization();
app.MapGet("/api/servicios/{id:int}", (int id) =>
    servicios.FirstOrDefault(s => s.Id == id) is { } servicio
        ? Results.Ok(servicio) : Results.NotFound()).RequireAuthorization();
app.Run();

