using RentalService.Validation;
using CreditsService;
using Grpc.Net.Client;
using Grpc.Core;
using CoreWCF;
using CoreWCF.Configuration;
using CoreWCF.Description;
using RentalService.Soap;
using RentalService.WebSockets;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "SCM-4269 Equipment Rental API";
        document.Info.Version = "1.0";
        document.Info.Description =
            "Equipment Rental REST API using gRPC, SOAP, WebSocket and JWT.";

        return Task.CompletedTask;
    });

    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        operation.Description =
            "Credits = Quantity * Days. Rental days must be between 1 and 4.";

        return Task.CompletedTask;
    });
});
builder.Services.AddServiceModelServices();
builder.Services.AddServiceModelMetadata();
builder.Services.AddSingleton<AvailabilityService>();
builder.Services.AddSingleton<NotificationManager>();

var jwtKey = Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? throw new InvalidOperationException("JWT_SECRET is required");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "SCM-4269",
            ValidAudience = "SCM-4269-API",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();
app.UseWebSockets();

app.UseServiceModel(serviceBuilder =>
{
    serviceBuilder.AddService<AvailabilityService>();

    serviceBuilder.AddServiceEndpoint<
        AvailabilityService,
        IAvailabilityService>(
            new BasicHttpBinding(),
            "/soap/availability"
        );
});

var metadata = app.Services
    .GetRequiredService<ServiceMetadataBehavior>();

metadata.HttpGetEnabled = true;

using var channel = GrpcChannel.ForAddress(
    Environment.GetEnvironmentVariable("GRPC_SERVER")
    ?? "https://localhost:7001");

var creditsClient = new Credits.CreditsClient(channel);

var notifications =
    app.Services.GetRequiredService<NotificationManager>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var rentals = new Dictionary<int, Rental>();

var resourceIds = new HashSet<string>
{
    "4269-R1",
    "4269-R2",
    "4269-R3"
};

int nextId = 1;

// GET RESOURCES
app.MapGet("/resources", async () =>
{
    try
    {
        var result = new Dictionary<string, int>();

        foreach (var resourceId in resourceIds)
        {
            var response = await creditsClient.GetCreditsAsync(
                new ResourceRequest
                {
                    ResourceId = resourceId
                });

            result[resourceId] = response.Remaining;
        }

        return Results.Ok(result);
    }
    catch (RpcException ex)
    {
        return GrpcError(ex);
    }

}).RequireAuthorization();

// GET ALL RENTALS
app.MapGet("/rentals", () =>
{
    return Results.Ok(rentals.Values);
}).RequireAuthorization();

// GET RENTAL BY ID
app.MapGet("/rentals/{id}", (int id) =>
{
    if (!rentals.TryGetValue(id, out var rental))
        return Results.NotFound("Rental not found");

    return Results.Ok(rental);

}).RequireAuthorization();

// CREATE RENTAL
app.MapPost("/rentals", async (RentalRequest request) =>
{
    if (!RentalValidator.IsValid(request.Quantity, request.Days))
    {
        return Results.BadRequest("Invalid quantity or days");
    }

    if (!resourceIds.Contains(request.ResourceId))
        return Results.NotFound("Resource not found");

    int required;

    try
    {
        required = checked(request.Quantity * request.Days);
    }
    catch (OverflowException)
    {
        return Results.BadRequest("Quantity is too large");
    }

    CreditsReply response;

    try
    {
        response = await creditsClient.ChangeCreditsAsync(
            new ChangeRequest
            {
                ResourceId = request.ResourceId,
                Amount = -required
            });
    }
    catch (RpcException ex)
    {
        return GrpcError(ex);
    }

    var rental = new Rental(
        nextId++,
        request.ResourceId,
        request.Quantity,
        request.Days
    );

    rentals[rental.Id] = rental;

    await notifications.NotifyAsync(
        rental.Id,
        rental.ResourceId,
        "Created",
        response.Remaining
    );

    return Results.Created(
        $"/rentals/{rental.Id}",
        rental
    );

}).RequireAuthorization();

// UPDATE RENTAL - ADMIN ONLY
app.MapPut("/rentals/{id}",
    async (int id, RentalRequest request) =>
{
    if (!rentals.TryGetValue(id, out var old))
        return Results.NotFound("Rental not found");

    if (!RentalValidator.IsValid(request.Quantity, request.Days))
    {
        return Results.BadRequest("Invalid quantity or days");
    }

    if (!resourceIds.Contains(request.ResourceId))
        return Results.NotFound("Resource not found");

    int oldCredits = old.Quantity * old.Days;
    int newCredits;

    try
    {
        newCredits = checked(request.Quantity * request.Days);
    }
    catch (OverflowException)
    {
        return Results.BadRequest("Quantity is too large");
    }

    CreditsReply response;

    try
    {
        if (old.ResourceId == request.ResourceId)
        {
            response = await creditsClient.ChangeCreditsAsync(
                new ChangeRequest
                {
                    ResourceId = request.ResourceId,
                    Amount = oldCredits - newCredits
                });
        }
        else
        {
            response = await creditsClient.ChangeCreditsAsync(
                new ChangeRequest
                {
                    ResourceId = request.ResourceId,
                    Amount = -newCredits
                });

            try
            {
                var released = await creditsClient.ChangeCreditsAsync(
                    new ChangeRequest
                    {
                        ResourceId = old.ResourceId,
                        Amount = oldCredits
                    });

                await notifications.NotifyAsync(
                    id,
                    old.ResourceId,
                    "Released",
                    released.Remaining
                );
            }
            catch
            {
                await creditsClient.ChangeCreditsAsync(
                    new ChangeRequest
                    {
                        ResourceId = request.ResourceId,
                        Amount = newCredits
                    });

                throw;
            }
        }
    }
    catch (RpcException ex)
    {
        return GrpcError(ex);
    }

    var updated = new Rental(
        id,
        request.ResourceId,
        request.Quantity,
        request.Days
    );

    rentals[id] = updated;

    await notifications.NotifyAsync(
        id,
        request.ResourceId,
        "Updated",
        response.Remaining
    );

    return Results.Ok(updated);

}).RequireAuthorization("AdminOnly");

// DELETE RENTAL - ADMIN ONLY
app.MapDelete("/rentals/{id}", async (int id) =>
{
    if (!rentals.TryGetValue(id, out var rental))
        return Results.NotFound("Rental not found");

    CreditsReply response;

    try
    {
        response = await creditsClient.ChangeCreditsAsync(
            new ChangeRequest
            {
                ResourceId = rental.ResourceId,
                Amount = rental.Quantity * rental.Days
            });
    }
    catch (RpcException ex)
    {
        return GrpcError(ex);
    }

    rentals.Remove(id);

    await notifications.NotifyAsync(
        id,
        rental.ResourceId,
        "Cancelled",
        response.Remaining
    );

    return Results.NoContent();

}).RequireAuthorization("AdminOnly");

// GRPC CONNECTION TEST
app.MapGet("/grpc-test", async () =>
{
    try
    {
        var response = await creditsClient.GetCreditsAsync(
            new ResourceRequest
            {
                ResourceId = "4269-R1"
            });

        return Results.Ok(new
        {
            ResourceId = response.ResourceId,
            Remaining = response.Remaining
        });
    }
    catch (RpcException ex)
    {
        return GrpcError(ex);
    }

}).RequireAuthorization();

// WEBSOCKET ENDPOINT
app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var token = context.Request.Query["token"].ToString();

    try
    {
        var handler = new JwtSecurityTokenHandler();

        handler.ValidateToken(
            token,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = "SCM-4269",
                ValidAudience = "SCM-4269-API",
                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey))
            },
            out _
        );
    }
    catch
    {
        context.Response.StatusCode = 401;
        return;
    }

    using var socket =
        await context.WebSockets.AcceptWebSocketAsync();

    var clientId = Guid.NewGuid();
    var buffer = new byte[4096];

    try
    {
        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                CancellationToken.None);

            if (result.MessageType == WebSocketMessageType.Close)
                break;

            var json = Encoding.UTF8.GetString(
                buffer, 0, result.Count);

            try
            {
                using var document = JsonDocument.Parse(json);

                var resourceId = document.RootElement
                    .GetProperty("resourceId")
                    .GetString();

                if (resourceId == null ||
                    !resourceIds.Contains(resourceId))
                {
                    await SendMessage(socket,
                        "{\"error\":\"Invalid resource ID\"}");
                    continue;
                }

                notifications.Subscribe(
                    resourceId, clientId, socket);

                await SendMessage(socket,
                    JsonSerializer.Serialize(new
                    {
                        subscribed = resourceId
                    }));
            }
            catch
            {
                await SendMessage(socket,
                    "{\"error\":\"Invalid JSON\"}");
            }
        }
    }
    finally
    {
        notifications.Remove(clientId);

        if (socket.State == WebSocketState.Open)
        {
            await socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                "Closed",
                CancellationToken.None);
        }
    }
});

// RESET CREDITS - ADMIN ONLY
app.MapPost("/reset", async () =>
{
    try
    {
        var response = await creditsClient.ResetCreditsAsync(
            new ResetRequest());

        if (response.Success)
        {
            rentals.Clear();
            nextId = 1;

            return Results.Ok(new
            {
                Message = "All credits and rentals reset successfully"
            });
        }

        return Results.Problem("Reset failed");
    }
    catch (RpcException ex)
    {
        return GrpcError(ex);
    }

}).RequireAuthorization("AdminOnly");

app.Run();

static async Task SendMessage(
    WebSocket socket,
    string message)
{
    var bytes = Encoding.UTF8.GetBytes(message);

    await socket.SendAsync(
        new ArraySegment<byte>(bytes),
        WebSocketMessageType.Text,
        true,
        CancellationToken.None);
}

static IResult GrpcError(RpcException ex)
{
    return ex.StatusCode switch
    {
        StatusCode.NotFound =>
            Results.NotFound(ex.Status.Detail),

        StatusCode.FailedPrecondition =>
            Results.Conflict(ex.Status.Detail),

        StatusCode.InvalidArgument =>
            Results.BadRequest(ex.Status.Detail),

        _ => Results.Problem(
            "CreditsService unavailable",
            statusCode: 503)
    };
}

record Rental(
    int Id,
    string ResourceId,
    int Quantity,
    int Days
);

record RentalRequest(
    string ResourceId,
    int Quantity,
    int Days
);
namespace RentalService
{
    public partial class Program { }
}