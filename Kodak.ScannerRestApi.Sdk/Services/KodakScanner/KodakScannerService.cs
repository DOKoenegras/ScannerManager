using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Kodak.ScannerRestApi.Sdk.Services.KodakScanner.Models;

namespace Kodak.ScannerRestApi.Sdk.Services.KodakScanner;

public interface IKodakScannerService
{
    Task<ScannerCapabilities> GetCapabilities(CancellationToken cancellationToken = default);

    Task<byte[]> GetImage(SessionId sessionId, int pageNumber, CancellationToken cancellationToken = default);
    Task<ScanMetadata> GetMetadata(SessionId sessionId, int pageNumber, CancellationToken cancellationToken = default);

    Task<ScannerSession> GetSession(SessionId sessionId, CancellationToken cancellationToken = default);
    Task<ScannerStatus> GetStatus(CancellationToken cancellationToken = default);

    Task SetConfig(SessionId sessionId, ScannerConfig config, CancellationToken cancellationToken = default);

    Task StartScan(SessionId sessionId, CancellationToken cancellationToken = default);

    Task<SessionId> StartSession(string name, CancellationToken cancellationToken = default);

    Task StopSession(SessionId sessionId, CancellationToken cancellationToken = default);
}

public class KodakScannerService(HttpClient httpClient) : IKodakScannerService
{
    private static readonly JsonSerializerOptions JsonSerializerOptions = new() { PropertyNameCaseInsensitive = true };


    public async Task<ScannerStatus> GetStatus(CancellationToken cancellationToken)
    {
        var response = await httpClient.GetAsync("/api/scanner/status", cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        var result = JsonSerializer.Deserialize<ScannerStatusResponse>(json, JsonSerializerOptions);

        if (result is null)
        {
            throw new ArgumentNullException(nameof(result));
        }

        return new ScannerStatus
        {
            Vid = result.Status.Vid,
            Pid = result.Status.Pid,
            Mfg = result.Status.Mfg,
            Mdl = result.Status.Mdl,
            ScannerState = result.Status.ScannerState,
            ErrorNum = result.Status.ErrorNum,
            EstimatedMaxNumImages = result.Status.EstimatedMaxNumImages,
            DisplayName = result.Status.DisplayName,
            HostName = result.Status.HostName,
            SerialNum = result.Status.SerialNum,
            PlatformVersion = result.Status.PlatformVersion,
            OCPUserName = result.Status.OcpUserName
        };
    }

    public async Task<ScannerCapabilities> GetCapabilities(CancellationToken cancellationToken)
    {
        var response = await httpClient.GetAsync("/api/scanner/capabilities?V2", cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        var result = JsonSerializer.Deserialize<ScannerCapabilitiesResponse>(json, JsonSerializerOptions);

        if (result is null)
        {
            throw new ArgumentNullException(nameof(result));
        }

        return new ScannerCapabilities
        {
            State = result.Configuration.State,
            ColorMode = result.Configuration.ColorMode,
            ScanSide = result.Configuration.ScanSide,
            DPI = result.Configuration.Dpi,
            SkipBlankPages = result.Configuration.SkipBlankPages
        };
    }

    public async Task<SessionId> StartSession(string name, CancellationToken cancellationToken)
    {
        var jsonRequest = JsonSerializer.Serialize(new { OCPUserName = name });

        var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

        var response = await httpClient.PostAsync("/api/session", content, cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        var result = JsonSerializer.Deserialize<StartSessionResponse>(json, JsonSerializerOptions);

        if (result is null)
        {
            throw new ArgumentNullException(nameof(result));
        }

        return new SessionId(result.SessionId);
    }

    public async Task<byte[]> GetImage(SessionId sessionId, int pageNumber, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/session/image/{pageNumber}");

        request.Headers.Add("SessionId", sessionId.Value);

        var response = await httpClient.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    public async Task<ScanMetadata> GetMetadata(SessionId sessionId, int pageNumber, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/session/metadata/{pageNumber}");

        request.Headers.Add("SessionId", sessionId.Value);

        var response = await httpClient.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        var result = JsonSerializer.Deserialize<ScannerMetadataResponse>(json, JsonSerializerOptions);

        if (result is null)
        {
            throw new ArgumentNullException(nameof(result));
        }

        return new ScanMetadata
        {
            BitDepth = result.Metadata.BitDepth,
            ImageHeight = result.Metadata.ImageHeight,
            ImageNum = result.Metadata.ImageNum,
            ImageSize = result.Metadata.ImageSize,
            ImageWidth = result.Metadata.ImageWidth,
            PaperSource = result.Metadata.PaperSource,
            SheetNum = result.Metadata.SheetNum,
            XResolution = result.Metadata.XResolution,
            YResolution = result.Metadata.YResolution
        };
    }

    public async Task<ScannerSession> GetSession(SessionId sessionId, CancellationToken cancellationToken)
    {
        var response = await httpClient.GetAsync($"/api/session?SessionId={sessionId}", cancellationToken);

        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        var result = JsonSerializer.Deserialize<ScannerSessionResponse>(json, JsonSerializerOptions);

        if (result is null)
        {
            throw new ArgumentNullException(nameof(result));
        }

        return new ScannerSession
        {
            Configuration = new ScannerSession.ScannerSessionConfiguration
            {
                ColorMode = result.Configuration.ColorMode,
                ScanSide = result.Configuration.ScanSide,
                DPI = result.Configuration.Dpi,
                SkipBlankPages = result.Configuration.SkipBlankPages
            },
            Status = new ScannerSession.ScannerSessionStatus
            {
                State = result.Status.State,
                ErrorNum = result.Status.ErrorNum,
                LastError = result.Status.LastError,
                PaperDetected = result.Status.PaperDetected,
                NumImagesStored = result.Status.NumImagesStored
            }
        };
    }

    public async Task SetConfig(SessionId sessionId, ScannerConfig config, CancellationToken cancellationToken)
    {
        var jsonRequest = JsonSerializer.Serialize(new
            {
                Configuration = new { config.DPI, ColorMode = config.ColorMode.ToString(), ScanSide = config.ScanSide.ToString(), SkipBlankPages = config.SkipBlankPages ? 1 : 0 }
            }
        );

        var content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

        content.Headers.Add("SessionId", sessionId.Value);

        var response = await httpClient.PutAsync("/api/session", content, cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task StartScan(SessionId sessionId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/session/StartScan");

        request.Headers.Add("SessionId", sessionId.Value);

        var response = await httpClient.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    public async Task StopSession(SessionId sessionId, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Delete, "/api/session");

        request.Headers.Add("SessionId", sessionId.Value);

        var response = await httpClient.SendAsync(request, cancellationToken);

        response.EnsureSuccessStatusCode();
    }


    public class ScannerMetadataResponse
    {
        public required ScannerMetadataResponseMetadata Metadata { get; set; }

        public class ScannerMetadataResponseMetadata
        {
            public int ImageNum { get; set; }
            public int SheetNum { get; set; }

            [JsonConverter(typeof(FallbackEnumConverter<PaperSource>))]
            public PaperSource PaperSource { get; set; }

            public int ImageSize { get; set; }
            public int ImageWidth { get; set; }
            public int ImageHeight { get; set; }
            public int XResolution { get; set; }
            public int YResolution { get; set; }
            public int BitDepth { get; set; }
        }
    }

    internal class ScannerSessionResponse
    {
        public required ScannerStatus Status { get; set; }
        public required ScannerConfiguration Configuration { get; set; }

        public class ScannerStatus
        {
            public int NumImagesStored { get; set; }

            [JsonConverter(typeof(FallbackEnumConverter<ScannerState>))]
            public ScannerState State { get; set; }

            public int ErrorNum { get; set; }

            public string? LastError { get; set; }

            [JsonConverter(typeof(ZeroOneBooleanConverter))]
            public bool PaperDetected { get; set; }
        }

        public class ScannerConfiguration
        {
            public required int Dpi { get; set; }

            [JsonConverter(typeof(FallbackEnumConverter<ScanSide>))]
            public required ScanSide ScanSide { get; set; }

            [JsonConverter(typeof(FallbackEnumConverter<ColorMode>))]
            public required ColorMode ColorMode { get; set; }

            [JsonConverter(typeof(ZeroOneBooleanConverter))]
            public required bool SkipBlankPages { get; set; }
        }
    }

    internal record StartSessionResponse
    {
        public required string SessionId { get; set; }
    }

    internal record ScannerCapabilitiesResponse(
        ScannerCapabilitiesResponse.ScannerCapabilitiesResponseConfiguration Configuration
    )
    {
        public class ScannerCapabilitiesResponseConfiguration
        {
            [JsonPropertyName("DPI")] public required List<int> Dpi { get; set; }

            [JsonConverter(typeof(FallbackEnumListConverter<ScanSide>))]
            public required List<ScanSide> ScanSide { get; set; }

            [JsonConverter(typeof(ZeroOneBooleanListConverter))]
            public required List<bool> SkipBlankPages { get; set; }

            [JsonConverter(typeof(FallbackEnumListConverter<ColorMode>))]
            public required List<ColorMode> ColorMode { get; set; }

            [JsonConverter(typeof(FallbackEnumListConverter<ScannerState>))]
            public required List<ScannerState> State { get; set; }
        }
    }


    public record ScannerStatusResponse(ScannerStatusResponse.ScannerStatusResponseStatus Status)
    {
        public class ScannerStatusResponseStatus
        {
            public string? Vid { get; set; }
            public string? Pid { get; set; }
            public string? Mfg { get; set; }
            public string? Mdl { get; set; }

            [JsonConverter(typeof(FallbackEnumConverter<ScannerState>))]
            public ScannerState ScannerState { get; set; }

            public int ErrorNum { get; set; }
            public int EstimatedMaxNumImages { get; set; }
            public string? DisplayName { get; set; }
            public string? HostName { get; set; }
            public string? SerialNum { get; set; }
            public string? PlatformVersion { get; set; }
            [JsonPropertyName("OCPUserName")] public string? OcpUserName { get; set; }
        }
    }
}