namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

public class ScannerStatus
{
    public required string? Vid { get; set; }
    public required string? Pid { get; set; }
    public required string? Mfg { get; set; }
    public required string? Mdl { get; set; }
    public required ScannerState ScannerState { get; set; }
    public required int ErrorNum { get; set; }
    public required int EstimatedMaxNumImages { get; set; }
    public required string? DisplayName { get; set; }
    public required string? HostName { get; set; }
    public required string? SerialNum { get; set; }
    public required string? PlatformVersion { get; set; }
    public required string? OCPUserName { get; set; }
}