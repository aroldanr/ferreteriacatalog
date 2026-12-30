using PdfSharp.Fonts;

namespace ferreteria_catalog.Services;

public sealed class CatalogoPdfFontResolver : IFontResolver
{
    private readonly string _fontDirectory;

    public CatalogoPdfFontResolver(string contentRootPath)
    {
        _fontDirectory = Path.Combine(contentRootPath, "fonts");
    }

    public FontResolverInfo? ResolveTypeface(string familyName, bool isBold, bool isItalic)
    {
        return familyName.Equals("Noto Sans", StringComparison.OrdinalIgnoreCase)
            ? new FontResolverInfo(isBold ? "NotoSans-Bold" : "NotoSans-Regular", false, isItalic)
            : null;
    }

    public byte[]? GetFont(string faceName)
    {
        var fileName = faceName switch
        {
            "NotoSans-Regular" => "NotoSans-Regular.ttf",
            "NotoSans-Bold" => "NotoSans-Bold.ttf",
            _ => null
        };

        return fileName == null ? null : File.ReadAllBytes(Path.Combine(_fontDirectory, fileName));
    }
}
