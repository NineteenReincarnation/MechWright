using MechWright.RimWorld;

namespace MechWright.App.ViewModels;

public sealed partial class MainWindowViewModel
{
    private DefCatalog.CatalogScan? _fieldEvidenceScan;

    public bool HasFieldEvidenceReport => _fieldEvidenceScan?.IsGameInstallation == true;

    public string GenerateFieldEvidenceReport(string format = "md")
    {
        var scan = _fieldEvidenceScan ??
            throw new InvalidOperationException(
                "请先通过“连接本机游戏字段”读取 RimWorld 安装目录。");
        return format.Trim().ToLowerInvariant() switch
        {
            "md" or "markdown" => FieldCoverageReport.Generate(scan),
            "json" => FieldCoverageReport.GenerateSampleJson(scan),
            "csv" => FieldCoverageReport.GenerateSampleCsv(scan),
            _ => throw new ArgumentOutOfRangeException(nameof(format),
                "支持的证据报告格式：Markdown、JSON、CSV。")
        };
    }

    private void UseFieldEvidenceScan(DefCatalog.CatalogScan scan)
    {
        _fieldEvidenceScan = scan.IsGameInstallation ? scan : null;
        Notify(nameof(HasFieldEvidenceReport));
    }
}
