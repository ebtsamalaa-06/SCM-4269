using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CreditsService;
using Grpc.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;
using Xunit;

using RentalProgram = RentalService.Program;

namespace SCM4269.Tests;

public class RentalApiTests
{
    private const string Secret =
        "SCM4269-Test-Secret-Key-12345678901234567890";

    private static string CreateToken(string role)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(Secret));

        var credentials = new SigningCredentials(
            key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "SCM-4269",
            audience: "SCM-4269-API",
            claims: new[]
            {
                new Claim(ClaimTypes.Name, "TestUser"),
                new Claim(ClaimTypes.Role, role)
            },
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler()
            .WriteToken(token);
    }

    private static WebApplicationFactory<RentalProgram> CreateFactory()
    {
        Environment.SetEnvironmentVariable(
            "JWT_SECRET",
            "SCM4269-Test-Secret-Key-12345678901234567890");

        Environment.SetEnvironmentVariable(
            "ASPNETCORE_ENVIRONMENT",
            "Development");

        return new WebApplicationFactory<RentalProgram>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting(
                    "urls",
                    "http://localhost:5161");
            });
    }

    private static HttpClient CreateClient(
        WebApplicationFactory<RentalProgram> factory,
        string role = "Admin")
    {
        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer", CreateToken(role));

        return client;
    }

    [Fact]
    public async Task MissingToken_Returns401()
    {
        await using var factory = CreateFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/rentals");

        Assert.Equal(HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task UserCannotDelete_Returns403()
    {
        await using var factory = CreateFactory();
        var client = CreateClient(factory, "User");

        var response = await client.DeleteAsync("/rentals/1");

        Assert.Equal(HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task AdminCanReadRentals()
    {
        await using var factory = CreateFactory();
        var client = CreateClient(factory);

        var response = await client.GetAsync("/rentals");

        Assert.Equal(HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task InvalidDays_Returns400()
    {
        await using var factory = CreateFactory();
        var client = CreateClient(factory);

        var request = new
        {
            ResourceId = "4269-R1",
            Quantity = 2,
            Days = 5
        };

        var response = await client.PostAsJsonAsync(
            "/rentals", request);

        Assert.Equal(HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task InvalidResource_Returns404()
    {
        await using var factory = CreateFactory();
        var client = CreateClient(factory);

        var request = new
        {
            ResourceId = "INVALID",
            Quantity = 2,
            Days = 3
        };

        var response = await client.PostAsJsonAsync(
            "/rentals", request);

        Assert.Equal(HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task MissingRental_Returns404()
    {
        await using var factory = CreateFactory();
        var client = CreateClient(factory);

        var response = await client.GetAsync(
            "/rentals/99999");

        Assert.Equal(HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task UserCannotUpdate_Returns403()
    {
        await using var factory = CreateFactory();
        var client = CreateClient(factory, "User");

        var request = new
        {
            ResourceId = "4269-R1",
            Quantity = 3,
            Days = 2
        };

        var response = await client.PutAsJsonAsync(
            "/rentals/1", request);

        Assert.Equal(HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}