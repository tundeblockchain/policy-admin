using System.Text;
using ClosedXML.Excel;
using PolicyAdmin.Service.Rates;
using PolicyAdmin.Service.Services;
using Xunit;

namespace PolicyAdmin.Api.Tests;

public class RateImportTests
{
    private const string Header = "Cover,Age,Smoker,SecondAge,SecondSmoker,TermYears,BenefitCode,CoverBand,AnnualRate";
    private const string Single = "Single,35,false,,,20,Life,A,1.25";
    private const string Other = "Single,42,true,,,20,Life,A,1.50";
    private const string Joint = "Joint,35,false,42,true,20,Life,A,2.75";
    private static readonly RateKey JointKey = new(new(35, false), new(42, true), 20, "Life", "A");
    private static readonly RateVersion Version = new(Guid.NewGuid(), Guid.NewGuid(),
        new(2027, 1, 1), new(2028, 1, 1));
    private static readonly RateGrid Grid = new(Version.ProductVersionId, new HashSet<RateKey>
    {
        JointKey, JointKey with { SecondLife = null },
        JointKey with { FirstLife = JointKey.SecondLife!, SecondLife = null }
    }, new HashSet<Guid> { Guid.NewGuid() }, RatePrecision: 8, AllowZeroRates: false);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ImportsDedicatedJointRates(bool excel)
    {
        using var source = excel ? Workbook(Joint) : Csv(Joint);
        var preview = new RateImportService().PreviewRateImport(source,
            excel ? RateFileFormat.Xlsx : RateFileFormat.Csv, Version, Grid);
        Assert.Empty(preview.Errors);
        Assert.Equal(2.75m, preview.AnnualRates[JointKey]);
        Assert.Equal(Version, preview.Version);
    }

    [Fact]
    public void TwoSinglesCannotReplaceMissingJointRate()
    {
        using var source = Csv("");
        var preview = new RateImportService().PreviewRateImport(source, RateFileFormat.Csv, Version, Grid);
        Assert.Equal(new RateError("MissingRate", Key: JointKey), Assert.Single(preview.Errors));
        Assert.Empty(preview.AnnualRates);
    }

    [Theory]
    [InlineData(Joint + "\n" + Joint, "DuplicateRate")]
    [InlineData("Joint,35,false,,,20,Life,A,1.25", "InvalidRow")]
    [InlineData("Single,35,false,42,true,20,Life,A,1.25", "InvalidRow")]
    [InlineData("Joint,35,false,42,true,20,Life,A,-1", "InvalidRow")]
    [InlineData("Joint,35,false,42,true,20,Life,B,1.25", "UnexpectedRate")]
    [InlineData("Joint,35,false,42,true,20,Life,A,1.123456789012345678901234567891", "InvalidRow")]
    [InlineData("Joint,35,false,42,true,20,,A,1", "InvalidRow")]
    [InlineData("Joint,35,false,42,true,20,Life,,1", "InvalidRow")]
    public void InvalidRowsDiscardEntirePreview(string row, string code)
    {
        using var source = Csv(row);
        var preview = new RateImportService().PreviewRateImport(source, RateFileFormat.Csv, Version, Grid);
        Assert.Contains(preview.Errors, error => error.Code == code);
        Assert.Empty(preview.AnnualRates);
    }

    [Fact]
    public void RejectsExistingVersionWrongProductAndEmptyPeriod()
    {
        foreach (var invalid in new[]
        {
            Version with { RateVersionId = Grid.ExistingRateVersions.Single() },
            Version with { ProductVersionId = Guid.NewGuid() },
            Version with { EffectiveTo = Version.EffectiveFrom }
        })
        {
            using var source = Csv(Joint);
            var result = new RateImportService().PreviewRateImport(source, RateFileFormat.Csv, invalid, Grid);
            Assert.Equal("InvalidVersion", Assert.Single(result.Errors).Code);
        }
    }

    [Fact]
    public void UsesInclusiveStartAndExclusiveEnd()
    {
        Assert.False(Version.CoversStartDate(Version.EffectiveFrom.AddDays(-1)));
        Assert.True(Version.CoversStartDate(Version.EffectiveFrom));
        Assert.False(Version.CoversStartDate(Version.EffectiveTo!.Value));
        Assert.True((Version with { EffectiveTo = null }).CoversStartDate(DateOnly.MaxValue));
    }

    [Fact]
    public void RejectsCorruptWorkbook()
    {
        using var source = Csv(Joint);
        var result = new RateImportService().PreviewRateImport(source, RateFileFormat.Xlsx, Version, Grid);
        Assert.Equal("InvalidFile", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void RejectsExpandedWorkbookAboveLimit()
    {
        using var source = Workbook(Joint);
        var validator = new RateImportService(new() { MaxWorkbookBytes = 1 });
        var result = validator.PreviewRateImport(source, RateFileFormat.Xlsx, Version, Grid);
        Assert.Equal("InvalidFile", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void ReversedLifeOrderIsDuplicate()
    {
        using var source = Csv(Joint + "\nJoint,42,true,35,false,20,Life,A,2.75");
        var result = new RateImportService().PreviewRateImport(source, RateFileFormat.Csv, Version, Grid);
        Assert.Equal("DuplicateRate", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void LimitsNumberOfDiagnostics()
    {
        using var source = Csv("invalid\ninvalid\ninvalid");
        var validator = new RateImportService(new() { MaxErrors = 1 });
        var result = validator.PreviewRateImport(source, RateFileFormat.Csv, Version, Grid);
        Assert.Single(result.Errors);
        Assert.Empty(result.AnnualRates);
    }

    private static MemoryStream Csv(string last) =>
        new(Encoding.UTF8.GetBytes($"{Header}\n{Single}\n{Other}\n{last}"));

    [Fact]
    public void ReadsSmallNumericWorkbookRateWithoutRounding()
    {
        using var source = Workbook(Joint, 0.00000001);
        var result = new RateImportService().PreviewRateImport(source, RateFileFormat.Xlsx, Version, Grid);
        Assert.Equal(0.00000001m, result.AnnualRates[JointKey]);
    }

    private static MemoryStream Workbook(string last, double? jointRate = null)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("Rates");
        sheet.Cell("A1").InsertData(new[] { Header, Single, Other, last }.Select(row => row.Split(',')));
        if (jointRate.HasValue)
            sheet.Cell("I4").Value = jointRate.Value;
        var stream = new MemoryStream();
        book.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }
}
