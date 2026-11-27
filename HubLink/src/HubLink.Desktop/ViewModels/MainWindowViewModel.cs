using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HubLink.Core;

namespace HubLink.Desktop.ViewModels;

/// <summary>
/// Presentation state for the shipment window. It owns no HTTP, no JSON and no CSV formatting: it
/// asks <see cref="IHubLinkClient"/> for data, applies the status filter, and reports what happened.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly IHubLinkClient _client;
    private readonly HubLinkOptions _options;

    private List<Shipment> _retrieved = new();

    public MainWindowViewModel(IHubLinkClient client, HubLinkOptions options)
        : this(client, options, autoLoad: true)
    {
    }

    /// <param name="autoLoad">
    /// The window starts retrieving immediately; tests pass false so they can control the first call.
    /// </param>
    public MainWindowViewModel(IHubLinkClient client, HubLinkOptions options, bool autoLoad)
    {
        _client = client;
        _options = options;

        StatusOptions = ShipmentStatuses.FilterOptions;
        _selectedStatus = ShipmentStatuses.All;

        if (autoLoad)
        {
            // Fire and forget is safe: RefreshAsync reports every failure through the view model.
            _ = RefreshAsync();
        }
    }

    // ------------------------------------------------------------------ configuration shown in the UI
    public string BranchCode => _options.BranchCode;
    public string ServiceAddress => _options.BaseAddress;
    public string BranchLabel => $"Branch {_options.BranchCode}";
    public string SourceLabel => $"{_options.BaseAddress}{_options.EndpointPath}";

    // ------------------------------------------------------------------ list + filter
    public IReadOnlyList<string> StatusOptions { get; }

    public ObservableCollection<ShipmentRowViewModel> Shipments { get; } = new();

    [ObservableProperty]
    private string _selectedStatus = ShipmentStatuses.All;

    partial void OnSelectedStatusChanged(string value) => ApplyFilter();

    // ------------------------------------------------------------------ summary (always the full retrieved set)
    [ObservableProperty]
    private ShipmentSummary _summary = ShipmentSummary.Empty;

    public int TotalCount => Summary.Total;
    public int PendingCount => Summary.Pending;
    public int InTransitCount => Summary.InTransit;
    public int DeliveredCount => Summary.Delivered;
    public int ExceptionCount => Summary.Exception;

    partial void OnSummaryChanged(ShipmentSummary value)
    {
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(PendingCount));
        OnPropertyChanged(nameof(InTransitCount));
        OnPropertyChanged(nameof(DeliveredCount));
        OnPropertyChanged(nameof(ExceptionCount));
    }

    // ------------------------------------------------------------------ transient state
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInteract))]
    private bool _isBusy;

    public bool CanInteract => !IsBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _isError;

    [ObservableProperty]
    private bool _isShowingPreviousData;

    [ObservableProperty]
    private string _lastLoadedText = "Not loaded yet";

    [ObservableProperty]
    private string _lastExportPath = string.Empty;

    public bool HasShipments => Shipments.Count > 0;
    public bool IsEmptyResult => !IsBusy && !IsError && Shipments.Count == 0 && Summary.Total == 0;

    public string FilteredCountText =>
        SelectedStatus == ShipmentStatuses.All
            ? $"{Shipments.Count} shipment(s)"
            : $"{Shipments.Count} of {Summary.Total} shipment(s) — {SelectedStatus}";

    // ------------------------------------------------------------------ commands
    [RelayCommand]
    public async Task RefreshAsync()
    {
        if (IsBusy)
            return;     // overlapping requests would produce misleading loading states

        IsBusy = true;
        IsError = false;
        StatusMessage = "Retrieving shipments from the service…";

        try
        {
            var response = await _client.GetShipmentsAsync();

            _retrieved = response.Shipments;
            LastLoadedText = $"Retrieved {DateTimeOffset.Now:dd MMM yyyy HH:mm:ss}";
            IsShowingPreviousData = false;

            ApplyFilter();

            StatusMessage = _retrieved.Count == 0
                ? $"The service returned no shipments for {response.BranchCode}."
                : $"Retrieved {_retrieved.Count} shipment(s) for {response.BranchCode}.";
        }
        catch (HubLinkException ex)
        {
            // A failed refresh is never reported as success, and old rows are only kept when they
            // are clearly labelled as previously loaded.
            IsShowingPreviousData = _retrieved.Count > 0;
            IsError = true;
            StatusMessage = DescribeFailure(ex);
        }
        catch (Exception ex)
        {
            IsShowingPreviousData = _retrieved.Count > 0;
            IsError = true;
            StatusMessage = "The shipments could not be retrieved: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
            RaiseListStateChanged();
        }
    }

    [RelayCommand]
    public async Task ExportAsync()
    {
        if (IsBusy)
            return;

        var displayed = Shipments.Select(row => row.Shipment).ToList();

        if (displayed.Count == 0)
        {
            IsError = true;
            StatusMessage = _retrieved.Count == 0
                ? "There are no shipments to export. Retrieve shipments first."
                : $"No shipments match the {SelectedStatus} filter, so there is nothing to export.";
            return;
        }

        IsBusy = true;
        try
        {
            var path = await ShipmentCsvExporter.WriteAsync(_options.ExportFolder, displayed, DateTimeOffset.Now);
            LastExportPath = path;
            IsError = false;
            StatusMessage = $"Exported {displayed.Count} shipment(s) to {path}";
        }
        catch (HubLinkException ex)
        {
            IsError = true;
            StatusMessage = ex.Message;
        }
        catch (Exception ex)
        {
            IsError = true;
            StatusMessage = "The report could not be exported: " + ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ------------------------------------------------------------------ helpers
    private void ApplyFilter()
    {
        var filtered = ShipmentFilter.Apply(_retrieved, SelectedStatus);

        Shipments.Clear();
        foreach (var shipment in filtered)
            Shipments.Add(new ShipmentRowViewModel(shipment));

        // The summary always describes every retrieved shipment, not the filtered view.
        Summary = ShipmentSummary.From(_retrieved);

        RaiseListStateChanged();
    }

    private void RaiseListStateChanged()
    {
        OnPropertyChanged(nameof(HasShipments));
        OnPropertyChanged(nameof(IsEmptyResult));
        OnPropertyChanged(nameof(FilteredCountText));
    }

    private static string DescribeFailure(HubLinkException ex) => ex.Kind switch
    {
        HubLinkFailure.Unreachable =>
            ex.Message + " Check that the HubLink service is running and that the configured address is correct.",
        HubLinkFailure.Timeout =>
            ex.Message + " The service may be busy or unreachable. Try refreshing again.",
        HubLinkFailure.HttpError => ex.Message,
        HubLinkFailure.InvalidResponse =>
            ex.Message + " No shipments were displayed from this response.",
        _ => ex.Message
    };
}
