using CoreWCF;
using CreditsService;
using Grpc.Net.Client;

namespace RentalService.Soap;

[ServiceContract(Namespace = "http://scm4269.com/soap")]
public interface IAvailabilityService
{
    [OperationContract]
    Task<int> GetAvailability(string resourceId);
}

public class AvailabilityService : IAvailabilityService
{
    public async Task<int> GetAvailability(string resourceId)
    {
        using var channel = GrpcChannel.ForAddress(
     Environment.GetEnvironmentVariable("GRPC_SERVER")
     ?? "https://localhost:7001");

        var client = new Credits.CreditsClient(channel);

        try
        {
            var response = await client.GetCreditsAsync(
                new ResourceRequest
                {
                    ResourceId = resourceId
                });

            return response.Remaining;
        }
        catch (Grpc.Core.RpcException)
        {
            throw new FaultException(
                "Invalid resource ID or CreditsService unavailable");
        }
    }
}