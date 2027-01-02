using PolicyAdmin.Service.Applications;
using Xunit;

namespace PolicyAdmin.Api.Tests.Applications;

public sealed class EvidenceFileTests
{
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";
    private static readonly byte[] Pdf = "%PDF-1.4\nstartxref\n0\n%%EOF\n"u8.ToArray();

    [Fact]
    public void RequiresMatchingExtensionContentTypeAndFileFraming()
    {
        var image = Convert.FromBase64String(Png);
        Assert.True(EvidenceFile.Valid("Test file.PNG", "image/png", image));
        Assert.True(EvidenceFile.Valid("Test.pdf", "application/pdf", Pdf));
        Assert.True(EvidenceFile.Valid("Test.jpg", "image/jpeg", [0xff, 0xd8, 0xff, 0xda, 0, 1, 0xff, 0xd9]));
        Assert.False(EvidenceFile.Valid("Test.pdf", "application/pdf", image));
        Assert.False(EvidenceFile.Valid("Test.jpg", "image/jpeg", [0xff, 0xd8, 0xff, 0xd9]));
        Assert.False(EvidenceFile.Valid("Test.png", "image/png", image[..^1]));
        Assert.False(EvidenceFile.Valid("Test.png", "image/png", null));
        Assert.False(EvidenceFile.Valid("Test.png", "image/png", []));
        image[8] = 0xff;
        Assert.False(EvidenceFile.Valid("Test.png", "image/png", image));
    }

    [Theory]
    [InlineData("../file.pdf")]
    [InlineData("file.pdf\r\nheader")]
    [InlineData("file.pdf.exe")]
    [InlineData("file\u202epdf.pdf")]
    [InlineData("C:\\file.pdf")]
    [InlineData("file.pdf ")]
    [InlineData(null)]
    public void RejectsUnsafeNames(string? name) =>
        Assert.False(EvidenceFile.Valid(name, "application/pdf", Pdf));

    [Fact]
    public void SizeLimitIsInclusive()
    {
        var file = new byte[EvidenceFile.MaximumBytes];
        "%PDF-1.4\n"u8.CopyTo(file);
        Pdf.CopyTo(file, file.Length - Pdf.Length);
        Assert.True(EvidenceFile.Valid("file.pdf", "application/pdf", file));
        Assert.False(EvidenceFile.Valid("file.pdf", "application/pdf", [.. file, 10]));
    }
}
