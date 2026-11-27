using HubLink.Core;
using HubLink.Desktop.ViewModels;
using Xunit;

namespace HubLink.Tests;

/// <summary>
/// AC-02, AC-03, AC-04, AC-05, AC-06, AC-07 and AC-08 at the presentation layer, using a fake
/// client so the expected values are exact. The HTTP path itself is covered by
/// <see cref="ApiIntegrationTests"/>.
/// </summary>
public class ViewModelTests
{
    private static MainWindowViewModel CreateViewModel(IHubLinkClient client, HubLinkOptions? options = null) =>
        new(client, options ?? TestConfig.Options(), autoLoad: false);

    // ---------------------------------------------------------------- AC-02
    [Fact]
    public async Task AC02_Filter_Shows_Only_Matching_Rows_And_All_Restores_Them()
    {
        var vm = CreateViewModel(new FakeClient(SampleData.Branch001()));
        await vm.RefreshAsync();

        vm.SelectedStatus = ShipmentStatuses.InTransit;
        Assert.Equal(2, vm.Shipments.Count);
        Assert.All(vm.Shipments, row => Assert.Equal(ShipmentStatuses.InTransit, row.Status));

        vm.SelectedStatus = ShipmentStatuses.Pending;
        Assert.Single(vm.Shipments);
        Assert.Equal("HUB-1002", vm.Shipments[0].TrackingNumber);

        vm.SelectedStatus = ShipmentStatuses.All;
        Assert.Equal(5, vm.Shipments.Count);
    }

    [Fact]
    public void AC02_FilterOptions_Include_All_And_The_Four_Statuses()
    {
        var vm = CreateViewModel(new FakeClient(SampleData.Branch001()));
        Assert.Equal(
            new[] { "All", "Pending", "InTransit", "Delivered", "Exception" },
            vm.StatusOptions);
    }

    [Fact]
    public async Task AC02_Filtering_Does_Not_Cost_Another_Http_Request()
    {
        var client = new FakeClient(SampleData.Branch001());
        var vm = CreateViewModel(client);

        await vm.RefreshAsync();
        Assert.Equal(1, client.Calls);

        vm.SelectedStatus = ShipmentStatuses.Delivered;
        vm.SelectedStatus = ShipmentStatuses.Exception;
        vm.SelectedStatus = ShipmentStatuses.All;

        Assert.Equal(1, client.Calls);
    }

    // ---------------------------------------------------------------- AC-03
    [Fact]
    public async Task AC03_Summary_Counts_Match_The_Retrieved_Records()
    {
        var vm = CreateViewModel(new FakeClient(SampleData.Branch001()));
        await vm.RefreshAsync();

        Assert.Equal(5, vm.TotalCount);
        Assert.Equal(1, vm.PendingCount);
        Assert.Equal(2, vm.InTransitCount);
        Assert.Equal(1, vm.DeliveredCount);
        Assert.Equal(1, vm.ExceptionCount);
        Assert.Equal(vm.TotalCount, vm.Shipments.Count);
    }

    [Fact]
    public async Task AC03_Summary_Describes_All_Retrieved_Shipments_While_A_Filter_Is_Active()
    {
        var vm = CreateViewModel(new FakeClient(SampleData.Branch001()));
        await vm.RefreshAsync();

        vm.SelectedStatus = ShipmentStatuses.Exception;

        Assert.Single(vm.Shipments);
        Assert.Equal(5, vm.TotalCount);          // still the whole retrieved set
        Assert.Equal(2, vm.InTransitCount);
    }

    // ---------------------------------------------------------------- AC-04
    [Fact]
    public async Task AC04_Refresh_Reports_Busy_Then_Completes_And_Updates_The_Data()
    {
        var client = new FakeClient(async _ =>
        {
            await Task.Delay(150);
            return SampleData.Branch001();
        });
        var vm = CreateViewModel(client);

        var refresh = vm.RefreshAsync();

        Assert.True(vm.IsBusy);                 // loading state is visible immediately
        Assert.False(vm.CanInteract);

        await refresh;

        Assert.False(vm.IsBusy);
        Assert.True(vm.CanInteract);
        Assert.Equal(5, vm.Shipments.Count);
        Assert.DoesNotContain("Not loaded", vm.LastLoadedText);
        Assert.Equal(1, client.Calls);
    }

    [Fact]
    public async Task AC04_Overlapping_Refresh_Is_Ignored_While_One_Is_In_Progress()
    {
        var release = new TaskCompletionSource();
        var client = new FakeClient(async _ =>
        {
            await release.Task;
            return SampleData.Branch001();
        });
        var vm = CreateViewModel(client);

        var first = vm.RefreshAsync();
        await vm.RefreshAsync();               // must return immediately, not queue a second request

        release.SetResult();
        await first;

        Assert.Equal(1, client.Calls);
    }

    // ---------------------------------------------------------------- AC-05 through the view model
    [Fact]
    public async Task AC05_Http_Error_Is_Shown_And_Not_Treated_As_Success()
    {
        var client = FakeClient.Throws(new HubLinkException(
            HubLinkFailure.HttpError,
            "The shipment service returned HTTP 500: Simulated server error.",
            500));

        var vm = CreateViewModel(client);
        await vm.RefreshAsync();

        Assert.True(vm.IsError);
        Assert.Contains("500", vm.StatusMessage);
        Assert.Contains("Simulated server error.", vm.StatusMessage);
        Assert.Empty(vm.Shipments);
        Assert.Equal("Not loaded yet", vm.LastLoadedText);
        Assert.False(vm.IsShowingPreviousData);
    }

    [Fact]
    public async Task AC05_A_Failed_Refresh_Keeps_Previous_Rows_Only_When_Flagged_As_Previous()
    {
        var shouldFail = false;
        var client = new FakeClient(_ => shouldFail
            ? Task.FromException<ShipmentResponse>(new HubLinkException(
                HubLinkFailure.Unreachable,
                "Could not reach the shipment service at http://127.0.0.1:5080."))
            : Task.FromResult(SampleData.Branch001()));

        var vm = CreateViewModel(client);
        await vm.RefreshAsync();
        Assert.Equal(5, vm.Shipments.Count);

        shouldFail = true;
        await vm.RefreshAsync();

        Assert.True(vm.IsError);
        Assert.True(vm.IsShowingPreviousData);          // clearly labelled, not passed off as fresh
        Assert.Equal(5, vm.Shipments.Count);            // previous data may remain visible
        Assert.Contains("Check that the HubLink service is running", vm.StatusMessage);
    }

    // ---------------------------------------------------------------- AC-06 through the view model
    [Fact]
    public async Task AC06_Empty_Result_Is_Not_Shown_As_An_Error()
    {
        var vm = CreateViewModel(new FakeClient(new ShipmentResponse { BranchCode = "BR-001" }));
        await vm.RefreshAsync();

        Assert.False(vm.IsError);
        Assert.True(vm.IsEmptyResult);
        Assert.Equal(0, vm.TotalCount);
        Assert.Empty(vm.Shipments);
        Assert.Contains("no shipments", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AC06_Invalid_Response_Is_Shown_As_An_Error()
    {
        var client = FakeClient.Throws(new HubLinkException(
            HubLinkFailure.InvalidResponse,
            "The response from the shipment service could not be read as shipment data."));

        var vm = CreateViewModel(client);
        await vm.RefreshAsync();

        Assert.True(vm.IsError);
        Assert.Contains("could not be read", vm.StatusMessage);
        Assert.Empty(vm.Shipments);
    }

    // ---------------------------------------------------------------- AC-07
    [Fact]
    public async Task AC07_Export_Writes_Only_The_Displayed_Rows()
    {
        var options = TestConfig.Options();
        var vm = CreateViewModel(new FakeClient(SampleData.Branch001()), options);

        await vm.RefreshAsync();
        vm.SelectedStatus = ShipmentStatuses.InTransit;
        await vm.ExportAsync();

        Assert.False(vm.IsError);
        Assert.True(File.Exists(vm.LastExportPath), vm.StatusMessage);

        var lines = await File.ReadAllLinesAsync(vm.LastExportPath);
        Assert.Equal(3, lines.Length);                                  // header + 2 InTransit rows
        Assert.Equal("TrackingNumber,Origin,Destination,Status,LastUpdatedUtc", lines[0]);
        Assert.All(lines.Skip(1), line => Assert.Contains(",InTransit,", line));

        Directory.Delete(Path.GetDirectoryName(vm.LastExportPath)!, recursive: true);
    }

    [Fact]
    public async Task AC07_Export_From_Real_Data_Escapes_Commas_And_Quotes()
    {
        var options = TestConfig.Options();
        var vm = CreateViewModel(new FakeClient(SampleData.Branch001()), options);

        await vm.RefreshAsync();
        await vm.ExportAsync();

        var csv = await File.ReadAllTextAsync(vm.LastExportPath);
        Assert.Contains("\"Butuan, Agusan del Norte\"", csv);
        Assert.Contains("\"Depot \"\"North\"\"\"", csv);

        Directory.Delete(Path.GetDirectoryName(vm.LastExportPath)!, recursive: true);
    }

    // ---------------------------------------------------------------- AC-08
    [Fact]
    public async Task AC08_Export_To_An_Unwritable_Folder_Reports_Failure()
    {
        var options = TestConfig.Options();
        options.ExportFolder = @"Z:\no-such-drive\hublink";     // no such drive exists

        var vm = CreateViewModel(new FakeClient(SampleData.Branch001()), options);
        await vm.RefreshAsync();
        await vm.ExportAsync();

        Assert.True(vm.IsError);
        Assert.Contains("could not be written", vm.StatusMessage);
        Assert.Equal(string.Empty, vm.LastExportPath);
    }

    [Fact]
    public async Task AC08_Export_With_Nothing_Displayed_Does_Not_Create_A_File()
    {
        var options = TestConfig.Options();
        var vm = CreateViewModel(new FakeClient(new ShipmentResponse { BranchCode = "BR-001" }), options);

        await vm.RefreshAsync();          // a valid but empty result
        await vm.ExportAsync();

        Assert.True(vm.IsError);
        Assert.Contains("no shipments", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(string.Empty, vm.LastExportPath);
        Assert.False(
            Directory.Exists(options.ExportFolder) &&
            Directory.EnumerateFiles(options.ExportFolder, "*.csv").Any(),
            "an empty export must not create a misleading report");
    }
}
