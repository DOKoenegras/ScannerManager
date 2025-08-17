namespace Kodak.ScannerRestApi.Sdk;

public class KodakScannerFactory(IKodakScannerServiceFactory kodakScannerServiceFactory) : IKodakScannerFactory
{
    public IKodakScanner CreateKodakScanner(KodakScannerOptions options)
    {
        if (options.ScannerAddress is null)
        {
            throw new ArgumentNullException(nameof(options.ScannerAddress), "Scanner address must be provided.");
        }

        var service = kodakScannerServiceFactory.CreateKodakScannerService(options.ScannerAddress);

        return new KodakScanner(options, service);
    }
}