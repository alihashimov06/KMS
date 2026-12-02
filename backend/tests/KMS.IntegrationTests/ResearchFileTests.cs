using System.IO.Compression;
using KMS.Infrastructure.Research;
using Xunit;

namespace KMS.IntegrationTests;

public class ResearchFileTests
{
    [Fact]
    public void WordTablesAndLabelledParagraphsBecomeEditableRecords()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open()))
            writer.Write("""
                <w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>
                <w:tbl><w:tr><w:tc><w:p><w:r><w:t>Tarix</w:t></w:r></w:p></w:tc><w:tc><w:p><w:r><w:t>Başlıq</w:t></w:r></w:p></w:tc></w:tr>
                <w:tr><w:tc><w:p><w:r><w:t>04.02.2025</w:t></w:r></w:p></w:tc><w:tc><w:p><w:r><w:t>Birinci iş</w:t></w:r></w:p></w:tc></w:tr></w:tbl>
                <w:p><w:r><w:t>Başlıq: İkinci iş</w:t></w:r></w:p><w:p><w:r><w:t>Kateqoriya: Kitab</w:t></w:r></w:p>
                </w:body></w:document>
                """);
        ms.Position = 0;
        var rows = ResearchFile.Read(ms, ".docx");
        Assert.Equal(2, rows.Count);
        Assert.Equal(("Birinci iş","2025-02-04"), (rows[0].Title,rows[0].ActivityDate));
        Assert.Equal(("İkinci iş","Kitab",""), (rows[1].Title,rows[1].Category,rows[1].ActivityDate));
    }
}
