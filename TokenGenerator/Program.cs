using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

var key = Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? throw new Exception("JWT_SECRET is required");

var role = args.Length > 0 ? args[0] : "User";

if (role != "User" && role != "Admin")
{
    Console.WriteLine("Role must be User or Admin");
    return;
}

var claims = new[]
{
    new Claim(ClaimTypes.Name, "SCM-4269-Student"),
    new Claim(ClaimTypes.Role, role)
};

var securityKey = new SymmetricSecurityKey(
    Encoding.UTF8.GetBytes(key));

var credentials = new SigningCredentials(
    securityKey,
    SecurityAlgorithms.HmacSha256);

var token = new JwtSecurityToken(
    issuer: "SCM-4269",
    audience: "SCM-4269-API",
    claims: claims,
    expires: DateTime.UtcNow.AddHours(1),
    signingCredentials: credentials
);

Console.WriteLine(
    new JwtSecurityTokenHandler().WriteToken(token));