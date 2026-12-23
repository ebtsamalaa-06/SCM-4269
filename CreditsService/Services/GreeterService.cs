using Grpc.Core;

namespace CreditsService.Services;

public class CreditsManager : Credits.CreditsBase
{
    private static readonly Dictionary<string, int> InitialCredits = new()
    {
        ["4269-R1"] = 4289,
        ["4269-R2"] = 4294,
        ["4269-R3"] = 4299
    };

    private static readonly Dictionary<string, int> CreditsData =
        new(InitialCredits);

    private static readonly object Sync = new();

    public override Task<ResetReply> ResetCredits(
        ResetRequest request,
        ServerCallContext context)
    {
        lock (Sync)
        {
            CreditsData.Clear();

            foreach (var resource in InitialCredits)
            {
                CreditsData[resource.Key] = resource.Value;
            }
        }

        return Task.FromResult(new ResetReply
        {
            Success = true
        });
    }

    public override Task<CreditsReply> GetCredits(
        ResourceRequest request,
        ServerCallContext context)
    {
        lock (Sync)
        {
            if (!CreditsData.TryGetValue(
                request.ResourceId, out var remaining))
            {
                throw new RpcException(
                    new Status(
                        StatusCode.NotFound,
                        "Resource not found"));
            }

            return Task.FromResult(new CreditsReply
            {
                ResourceId = request.ResourceId,
                Remaining = remaining
            });
        }
    }

    public override Task<CreditsReply> ChangeCredits(
        ChangeRequest request,
        ServerCallContext context)
    {
        lock (Sync)
        {
            if (!CreditsData.TryGetValue(
                request.ResourceId, out var current))
            {
                throw new RpcException(
                    new Status(
                        StatusCode.NotFound,
                        "Resource not found"));
            }

            long newBalance = (long)current + request.Amount;

            int maxCapacity = InitialCredits[request.ResourceId];

            if (newBalance < 0 || newBalance > maxCapacity)
            {
                throw new RpcException(
                    new Status(
                        StatusCode.FailedPrecondition,
                        "Insufficient credits or capacity exceeded"));
            }

            CreditsData[request.ResourceId] = (int)newBalance;

            return Task.FromResult(new CreditsReply
            {
                ResourceId = request.ResourceId,
                Remaining = (int)newBalance
            });
        }
    }
}