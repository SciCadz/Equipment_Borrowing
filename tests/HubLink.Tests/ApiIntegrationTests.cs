using HubLink.Core;
using Xunit;

namespace HubLink.Tests;

/// <summary>
/// AC-01, AC-05 and AC-06 exercised against the real service: these tests make actual HTTP
/// requests, so Start-HubLink.cmd must be running. They are deliberately not mocked - the task
/// requires evidence of real integration, not simulated data.
/// </summary>
public class ApiIntegrationTests
{
    private const string Br001Tracking = "HUB-1001";

    // ---------------------------------------------------------------- AC-01
    [Fact]
    public async Task AC01_Retrieves_The_Branch_Shipments_Over_Http()
    {
        await EnsureServiceIsRunningAsync();

        using var client = TestConfig.Client();
        var response = await client.GetShipmentsAsync();

        Assert.Equal("BR-001", response.BranchCode);
        Assert.Equal(5, response.Shipments.Count);
        Assert.Contains(response.Shipments, s => s.TrackingNumber == Br001Tracking);

        // Every required field arrived and was parsed.
        Assert.All(response.Shipments, shipment =>
        {
            Assert.False(string.IsNullOrWhiteSpace(shipment.TrackingNumber));
            Assert.False(string.IsNullOrWhiteSpace(shipment.Origin));
            Assert.False(string.IsNullOrWhiteSpace(shipment.Destination));
            Assert.Contains(shipment.Status,
                new[] { ShipmentStatuses.Pending, ShipmentStatuses.InTransit, ShipmentStatuses.Delivered, ShipmentStatuses.Exception });
            Assert.NotEqual(default, shipment.LastUpdatedUtc);
        });

        Assert.Equal(5, response.Shipments.Select(s => s.TrackingNumber).Distinct().Count());
    }

    [Fact]
    public async Task AC01_Other_Branches_Return_Their_Own_Records()
    {
        await EnsureServiceIsRunningAsync();

        using var br002 = new HubLinkClient(OptionsFor("BR-002"));
        using var br003 = new HubLinkClient(OptionsFor("BR-003"));

        Assert.Equal(2, (await br002.GetShipmentsAsync()).Shipments.Count);
        Assert.Single((await br003.GetShipmentsAsync()).Shipments);
    }

    // ---------------------------------------------------------------- AC-05
    [Fact]
    public async Task AC05_Server_Error_Is_Reported_As_An_Http_Failure()
    {
        await EnsureServiceIsRunningAsync();

        using var client = TestConfig.Client(mode: "server-error");
        var ex = await Assert.ThrowsAsync<HubLinkException>(() => client.GetShipmentsAsync());

        Assert.Equal(HubLinkFailure.HttpError, ex.Kind);
        Assert.Equal(500, ex.StatusCode);
        Assert.Contains("Simulated server error.", ex.Message);
    }

    [Fact]
    public async Task AC05_Bad_Request_Is_Reported_With_The_Service_Message()
    {
        await EnsureServiceIsRunningAsync();

        using var client = TestConfig.Client(mode: "bad-request");
        var ex = await Assert.ThrowsAsync<HubLinkException>(() => client.GetShipmentsAsync());

        Assert.Equal(HubLinkFailure.HttpError, ex.Kind);
        Assert.Equal(400, ex.StatusCode);
        Assert.Contains("Simulated bad request.", ex.Message);
    }

    [Fact]
    public async Task AC05_Unreachable_Service_Is_Reported_As_A_Connection_Failure()
    {
        var options = TestConfig.Options();
        options.BaseAddress = "http://127.0.0.1:59900";   // nothing listens here

        using var client = new HubLinkClient(options);
        var ex = await Assert.ThrowsAsync<HubLinkException>(() => client.GetShipmentsAsync());

        Assert.Equal(HubLinkFailure.Unreachable, ex.Kind);
        Assert.Contains("Could not reach", ex.Message);
    }

    [Fact]
    public async Task AC05_Request_Timeout_Is_Reported_As_A_Timeout()
    {
        await EnsureServiceIsRunningAsync();

        // The delay mode holds the response for 10 seconds; the client gives up after 2.
        using var client = TestConfig.Client(timeoutSeconds: 2, mode: "delay");
        var ex = await Assert.ThrowsAsync<HubLinkException>(() => client.GetShipmentsAsync());

        Assert.Equal(HubLinkFailure.Timeout, ex.Kind);
    }

    // ---------------------------------------------------------------- AC-06
    [Fact]
    public async Task AC06_Empty_Response_Is_A_Successful_Empty_Result()
    {
        await EnsureServiceIsRunningAsync();

        using var client = TestConfig.Client(mode: "empty");
        var response = await client.GetShipmentsAsync();

        Assert.Equal("BR-001", response.BranchCode);
        Assert.Empty(response.Shipments);
    }

    [Fact]
    public async Task AC06_Invalid_Json_Is_Reported_As_An_Unusable_Response()
    {
        await EnsureServiceIsRunningAsync();

        using var client = TestConfig.Client(mode: "invalid-json");
        var ex = await Assert.ThrowsAsync<HubLinkException>(() => client.GetShipmentsAsync());

        Assert.Equal(HubLinkFailure.InvalidResponse, ex.Kind);
    }

    [Fact]
    public async Task AC06_Malformed_Branch_Is_Rejected_By_The_Service()
    {
        await EnsureServiceIsRunningAsync();

        using var client = new HubLinkClient(OptionsFor("br-001"));   // lowercase is invalid
        var ex = await Assert.ThrowsAsync<HubLinkException>(() => client.GetShipmentsAsync());

        Assert.Equal(HubLinkFailure.HttpError, ex.Kind);
        Assert.Equal(400, ex.StatusCode);
        Assert.Contains("branchCode", ex.Message);
    }

    // ---------------------------------------------------------------- helpers
    private static HubLinkOptions OptionsFor(string branch)
    {
        var options = TestConfig.Options();
        options.BranchCode = branch;
        return options;
    }

    private static async Task EnsureServiceIsRunningAsync()
    {
        try
        {
            using var probe = TestConfig.Client(timeoutSeconds: 5);
            await probe.GetShipmentsAsync();
        }
        catch (HubLinkException ex)
        {
            Assert.Fail(
                $"The HubLink service is not reachable at {TestConfig.BaseAddress}. " +
                $"Start Start-HubLink.cmd (or Start-HubLink-5081.cmd) before running the integration tests. {ex.Message}");
        }
    }
}
