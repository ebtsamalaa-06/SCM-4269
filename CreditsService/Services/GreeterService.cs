
using Grpc.Core;

namespace CreditsService.Services;

public class CreditsManager : Credits.CreditsBase
{
    private static readonly Dictionary<string, int> CreditsData = new()
    {
        ["4269-R1"] = 4289,
        ["4269-R2"] = 4294,
        ["4269-R3"] = 4299
    };

    public override Task<CreditsReply> GetCredits(
        ResourceRequest request,
        ServerCallContext context)
    {
        if (!CreditsData.ContainsKey(request.ResourceId))
            throw new RpcException(
                new Status(StatusCode.NotFound, "Resource not found"));

        return Task.FromResult(new CreditsReply
        {
            ResourceId = request.ResourceId,
            Remaining = CreditsData[request.ResourceId]
        });
    }

    public override Task<CreditsReply> ChangeCredits(
        ChangeRequest request,
        ServerCallContext context)
    {
        if (!CreditsData.ContainsKey(request.ResourceId))
            throw new RpcException(
                new Status(StatusCode.NotFound, "Resource not found"));

        int newBalance = CreditsData[request.ResourceId] + request.Amount;

        if (newBalance < 0)
            throw new RpcException(
                new Status(StatusCode.FailedPrecondition,
                "Insufficient credits"));

        CreditsData[request.ResourceId] = newBalance;

        return Task.FromResult(new CreditsReply
        {
            ResourceId = request.ResourceId,
            Remaining = newBalance
        });
    }
}
