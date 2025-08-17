using Kodak.ScannerRestApi.Sdk.Services.KodakScanner;
using Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

namespace Kodak.ScannerRestApi.Sdk;

public class KodakScanner : IKodakScanner, IAsyncDisposable
{
    public KodakScannerState State { get; private set; }

    private readonly Lock _changeStateLock = new();

    private readonly Lock _cleanupLock = new();

    private readonly IKodakScannerService _kodakScannerService;
    private readonly KodakScannerOptions _options;

    private Task<ScanResult>? _scanningTask;

    private ScanOperationId? _scanOperationId;
    private SessionId? _sessionId;
    private CancellationTokenSource _startScanCancellationTokenSource;

    internal KodakScanner(KodakScannerOptions options, IKodakScannerService kodakScannerService)
    {
        _options = options;
        _kodakScannerService = kodakScannerService;
    }

    public async ValueTask DisposeAsync()
    {
        await CleanupAsync();
    }

    public event EventHandler<ScanCompletedEventArgs> ScanCompleted;
    public event EventHandler<StateChangedEventArgs> StateChanged;


    public async Task<ScanOperation> Start(StartScanOptions options, CancellationToken cancellationToken = default)
    {
        TrySetState(KodakScannerState.Scanning);

        _startScanCancellationTokenSource = new CancellationTokenSource();
        _scanOperationId = new ScanOperationId(Guid.NewGuid());

        try
        {
            var cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _startScanCancellationTokenSource.Token);

            _sessionId = await _kodakScannerService.StartSession(options.Name, cancellationTokenSource.Token);

            var config = new ScannerConfig(options.Dpi, options.ScanSide, options.ColorMode, options.SkipBlankPages);

            await _kodakScannerService.SetConfig(_sessionId, config, cancellationTokenSource.Token);

            await _kodakScannerService.StartScan(_sessionId, cancellationTokenSource.Token);

            cancellationToken.ThrowIfCancellationRequested();

            _scanningTask = BeginPolling();
        }
        catch
        {
            await TryStopCurrentSession(CancellationToken.None);

            throw;
        }

        return new ScanOperation(_scanOperationId, _scanningTask);
    }

    public async Task Cancel()
    {
        if (State is KodakScannerState.Ready)
        {
            return;
        }

        TrySetState(KodakScannerState.Cancelling);

        await _startScanCancellationTokenSource.CancelAsync();

        await TryStopCurrentSession();

        TrySetState(KodakScannerState.Ready);
    }


    private async Task<ScanResult> BeginPolling(TimeSpan? interval = null)
    {
        var cancellationToken = _startScanCancellationTokenSource.Token;

        interval ??= TimeSpan.FromSeconds(1);

        int numOfImages;

        while (true)
        {
            await Task.Delay(interval.Value, cancellationToken);

            var session = await _kodakScannerService.GetSession(_sessionId!, cancellationToken);
            var state = session.Status.State;

            if (state is ScannerState.Scanning)
            {
                continue;
            }

            if (state is ScannerState.Error)
            {
                throw new Exception("An error occurred during scanning. Error details: " + session.Status.LastError);
            }

            if (state is not ScannerState.DoneScanning)
            {
                throw new ArgumentOutOfRangeException("Didn't expect scanner state: " + state);
            }

            numOfImages = session.Status.NumImagesStored;

            break;
        }

        var scanResult = await FinishScan(numOfImages, cancellationToken);

        return scanResult;
    }

    private async Task<ScanResult> FinishScan(int numOfImages, CancellationToken cancellationToken)
    {
        var pages = new Dictionary<int, PageData>();

        for (var pageNumber = 1; pageNumber <= numOfImages; pageNumber++)
        {
            var metadata = await _kodakScannerService.GetMetadata(_sessionId!, pageNumber, cancellationToken);
            var imageData = await _kodakScannerService.GetImage(_sessionId!, pageNumber, cancellationToken);

            var pageMetadata = new PageMetadata(
                metadata.ImageNum,
                metadata.SheetNum,
                metadata.PaperSource,
                metadata.ImageSize,
                metadata.ImageWidth,
                metadata.ImageHeight,
                metadata.XResolution,
                metadata.YResolution,
                metadata.BitDepth
            );

            pages[pageNumber] = new PageData(imageData, pageMetadata);
        }

        var result = new ScanResult(_scanOperationId!, pages);

        TryTriggerScanCompleted(result);

        await TryStopCurrentSession(CancellationToken.None);

        TrySetState(KodakScannerState.Ready);

        return result;
    }

    private void TryTriggerScanCompleted(ScanResult result)
    {
        try
        {
            ScanCompleted?.Invoke(this, new ScanCompletedEventArgs(result));
        }
        catch
        {
            // ignore exceptions in event handlers to prevent breaking the state machine
        }
    }

    private async Task TryStopCurrentSession(CancellationToken cancellationToken = default)
    {
        try
        {
            await _kodakScannerService.StopSession(_sessionId!, cancellationToken);
        }
        catch (HttpRequestException)
        {
            // ignore errors
        }
    }

    private void TrySetState(KodakScannerState newState)
    {
        if (newState is KodakScannerState.Destroyed)
        {
            throw new InvalidOperationException("Cannot set state to Destroyed directly. Use CleanupAsync method instead.");
        }

        lock (_changeStateLock)
        {
            if (!State.IsStateTransitionAllowed(newState))
            {
                throw new InvalidOperationException($"State transition from {State} to {newState} is not allowed!");
            }

            SetState(newState);
        }
    }

    private void SetState(KodakScannerState state)
    {
        if (State == state)
        {
            return;
        }

        var currentState = State;

        State = state;

        try
        {
            StateChanged(this, new StateChangedEventArgs(currentState, state));
        }
        catch
        {
            // ignore exceptions in event handlers to prevent breaking the state machine
        }
    }

    private async Task CleanupAsync()
    {
        try
        {
            SetState(KodakScannerState.Destroyed);
        }
        catch
        {
            // ignore exceptions when setting state
        }

        if (_sessionId is null)
        {
            return;
        }

        SessionId sessionId;

        lock (_cleanupLock)
        {
            sessionId = _sessionId;

            if (sessionId is not null)
            {
                _sessionId = null;
            }
        }

        if (sessionId is null)
        {
            return;
        }

        try
        {
            await _kodakScannerService.StopSession(sessionId, CancellationToken.None);
        }
        catch (HttpRequestException)
        {
            // ignore cleanup errors
        }
    }
}

public record StartScanOptions(
    string Name,
    int Dpi,
    ScanSide ScanSide,
    ColorMode ColorMode,
    bool SkipBlankPages
)
{
    private const string DefaultName = "Auto Scan";
    private const ScanSide DefaultScanSide = ScanSide.Duplex;
    private const ColorMode DefaultColorMode = ColorMode.Color;
    private const bool DefaultSkipBlankPages = true;
    private const int DefaultDpi = 300;

    public StartScanOptions(string Name = DefaultName) : this(Name, DefaultDpi, DefaultScanSide, DefaultColorMode, DefaultSkipBlankPages) { }
}

public class ScanOperation
{
    private readonly Task<ScanResult> _scanningTask;
    public ScanOperationId Id { get; set; }

    internal ScanOperation(ScanOperationId id, Task<ScanResult> scanningTask)
    {
        Id = id;
        _scanningTask = scanningTask;
    }

    public async Task<ScanResult> WaitUntilCompleted(CancellationToken cancellationToken = default) => await _scanningTask.WaitAsync(cancellationToken);
}

public record ScanOperationId(Guid Value);

public class StateChangedEventArgs : EventArgs
{
    public KodakScannerState PreviousState { get; }
    public KodakScannerState NewState { get; }

    public StateChangedEventArgs(KodakScannerState previousState, KodakScannerState newState)
    {
        PreviousState = previousState;
        NewState = newState;
    }
}

public class ScanCompletedEventArgs(ScanResult Result) : EventArgs;

public enum KodakScannerState
{
    Ready,
    Destroyed,
    Scanning,
    Cancelling
}

public record ScanResult(ScanOperationId OperationId, IDictionary<int, PageData> Pages);

public record PageData(byte[] Data, PageMetadata Metadata);

public record PageMetadata(int ImageNum, int SheetNum, PaperSource PaperSource, int ImageSize, int ImageWidth, int ImageHeight, int XResolution, int YResolution, int BitDepth);

public static class ScannerStateExtensions
{
    public static bool IsStateTransitionAllowed(this KodakScannerState fromState, KodakScannerState toState)
    {
        return (fromState, toState) switch
        {
            (KodakScannerState.Ready, KodakScannerState.Scanning) => true,
            (KodakScannerState.Scanning, KodakScannerState.Ready) => true,
            (KodakScannerState.Scanning, KodakScannerState.Cancelling) => true,
            (_, KodakScannerState.Destroyed) => true,
            _ => false
        };
    }
}