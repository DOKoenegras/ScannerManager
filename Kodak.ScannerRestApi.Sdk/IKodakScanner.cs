namespace Kodak.ScannerRestApi.Sdk;

public interface IKodakScanner
{
    KodakScannerState State { get; }

    Task Cancel();

    Task<ScanOperation> Start(StartScanOptions options, CancellationToken cancellationToken = default);

    event EventHandler<StateChangedEventArgs> StateChanged;
    event EventHandler<ScanCompletedEventArgs> ScanCompleted;
}