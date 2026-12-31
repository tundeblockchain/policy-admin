using PolicyAdmin.Service.Rates;

namespace PolicyAdmin.Service.Interfaces;

internal interface IRateImportService
{
    RatePreview PreviewRateImport(Stream source, RateFileFormat format, RateVersion candidate,
        RateGrid configuration, CancellationToken cancellationToken = default);
}
