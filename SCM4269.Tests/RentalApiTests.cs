using RentalProgram = RentalService.Program;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace SCM4269.Tests;

public class RentalApiTests
{
    [Fact]
    public async Task GetRentalsWithoutToken_Returns401()
    {
        Environment.SetEnvironmentVariable(
            "JWT_SECRET",
            "SCM4269-Test-Secret-Key-12345678901234567890");

        Environment.SetEnvironmentVariable(
            "ASPNETCORE_ENVIRONMENT",
            "Development");

        await using var factory =
            new WebApplicationFactory<RentalProgram>();

        var client = factory.CreateClient();

        var response = await client.GetAsync("/rentals");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task PostWithoutToken_Returns401()
    {
        Environment.SetEnvironmentVariable(
            "JWT_SECRET",
            "SCM4269-Test-Secret-Key-12345678901234567890");

        Environment.SetEnvironmentVariable(
            "ASPNETCORE_ENVIRONMENT",
            "Development");

        await using var factory =
            new WebApplicationFactory<RentalProgram>();

        var client = factory.CreateClient();

        var request = new
        {
            ResourceId = "4269-R1",
            Quantity = 2,
            Days = 3
        };

        var response = await client.PostAsJsonAsync(
            "/rentals", request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task DeleteWithoutToken_Returns401()
    {
        Environment.SetEnvironmentVariable(
            "JWT_SECRET",
            "SCM4269-Test-Secret-Key-12345678901234567890");

        Environment.SetEnvironmentVariable(
            "ASPNETCORE_ENVIRONMENT",
            "Development");

        await using var factory =
       new WebApplicationFactory<RentalProgram>();

        var client = factory.CreateClient();

        var response = await client.DeleteAsync("/rentals/1");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}