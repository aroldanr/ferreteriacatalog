using ferreteria_catalog.Models.CustomEntities;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;
using Image = SixLabors.ImageSharp.Image;

namespace ferreteria_catalog.Services;

public sealed class CatalogoPdfGenerator
{
    private readonly string _contentRoot;
    public int ImagenesOmitidas { get; private set; }

    public CatalogoPdfGenerator(string contentRoot)
    {
        _contentRoot = contentRoot;
    }

    public MemoryStream Generar(string sucursal, IReadOnlyList<ProductoDTO> productos)
    {
        using var documento = new PdfDocument();
        documento.Info.Title = sucursal == "chulin" ? "Catálogo Ferretería Chulín" : "Catálogo Ferretería Ruiz Cardoza";
        var imagenes = new Dictionary<string, XImage>(StringComparer.OrdinalIgnoreCase);
        var flujosImagen = new List<MemoryStream>();
        var imagenesProductos = new CatalogoImagenes(_contentRoot);

        try
        {
            var portada = sucursal == "chulin" ? "PORTADA CHULIN 02.jpg.jpeg" : "PORTADA FERRETERUA RUZ CARDOZA.jpg.jpeg";
            var paginaPortada = documento.AddPage();
            paginaPortada.Size = PdfSharp.PageSize.A4;
            using (var grafico = XGraphics.FromPdfPage(paginaPortada))
            {
                var imagen = ObtenerImagen(Path.Combine(_contentRoot, "images_pdf_catalog", portada), imagenes);
                grafico.DrawImage(imagen!, 0, 0, paginaPortada.Width.Point, paginaPortada.Height.Point);
            }

            var totalPaginas = Math.Max(1, (productos.Count + 8) / 9);
            for (var indicePagina = 0; indicePagina < totalPaginas; indicePagina++)
            {
                var pagina = documento.AddPage();
                pagina.Size = PdfSharp.PageSize.A4;
                using var grafico = XGraphics.FromPdfPage(pagina);
                DibujarPagina(grafico, pagina, sucursal, productos.Skip(indicePagina * 9).Take(9).ToList(), indicePagina + 2, imagenes, flujosImagen, imagenesProductos);
            }

            var salida = new MemoryStream();
            documento.Save(salida, false);
            salida.Position = 0;
            return salida;
        }
        finally
        {
            foreach (var imagen in imagenes.Values)
            {
                imagen.Dispose();
            }
            foreach (var flujo in flujosImagen)
            {
                flujo.Dispose();
            }
        }
    }

    private void DibujarPagina(XGraphics grafico, PdfPage pagina, string sucursal, IReadOnlyList<ProductoDTO> productos, int numeroPagina, Dictionary<string, XImage> imagenes, List<MemoryStream> flujosImagen, CatalogoImagenes imagenesProductos)
    {
        var ancho = pagina.Width.Point;
        var alto = pagina.Height.Point;
        var esChulin = sucursal == "chulin";
        var marca = productos.Select(x => string.IsNullOrWhiteSpace(x.Marca) ? "Sin marca" : x.Marca)
            .Distinct().Take(3).ToList();
        var tituloMarca = marca.Count switch
        {
            0 => "Sin resultados",
            1 => marca[0],
            2 => $"{marca[0]} / {marca[1]}",
            _ => "Varias marcas"
        };
        var negrita = new XFont("Noto Sans", 12, XFontStyleEx.Bold);
        var texto = new XFont("Noto Sans", 9, XFontStyleEx.Regular);
        var pequeno = new XFont("Noto Sans", 8, XFontStyleEx.Regular);
        var negro = XBrushes.Black;

        if (esChulin)
        {
            grafico.DrawString("FERRETERÍA CHULÍN", negrita, negro, new XRect(18, 12, 280, 26), XStringFormats.CenterLeft);
            grafico.DrawRectangle(XBrushes.Black, ancho - 235, 9, 217, 30);
            grafico.DrawString(Recortar(grafico, tituloMarca, texto, 201), texto, XBrushes.White, new XRect(ancho - 227, 11, 201, 26), XStringFormats.CenterRight);
        }
        else
        {
            grafico.DrawRectangle(XBrushes.Black, 18, 9, 255, 30);
            grafico.DrawString("FERRETERÍA RUIZ CARDOZA", negrita, XBrushes.White, new XRect(26, 10, 243, 28), XStringFormats.CenterLeft);
            grafico.DrawRectangle(XBrushes.Black, ancho - 235, 9, 217, 30);
            grafico.DrawString(Recortar(grafico, tituloMarca, texto, 201), texto, XBrushes.White, new XRect(ancho - 227, 11, 201, 26), XStringFormats.CenterRight);
        }

        if (productos.Count == 0)
        {
            grafico.DrawString("No hay productos para este filtro", negrita, negro, new XRect(40, 170, ancho - 80, 40), XStringFormats.Center);
        }

        var anchoTarjeta = (ancho - 36) / 3;
        for (var indice = 0; indice < productos.Count; indice++)
        {
            var producto = productos[indice];
            var columna = indice % 3;
            var fila = indice / 3;
            var x = 18 + columna * anchoTarjeta;
            var y = 50 + fila * 235;
            var borde = esChulin ? new XPen(XColor.FromArgb(185, 110, 65), 0.7) : new XPen(XColor.FromArgb(230, 230, 230), 0.7);
            if (columna < 2) grafico.DrawLine(borde, x + anchoTarjeta, y, x + anchoTarjeta, y + 230);
            if (fila < 2) grafico.DrawLine(borde, x, y + 230, x + anchoTarjeta, y + 230);

            var rutaImagen = imagenesProductos.RutaPara(producto.Codigo);
            var imagen = rutaImagen == null ? null : ObtenerImagen(rutaImagen, imagenes, flujosImagen, optimizar: true);
            if (imagen == null) ImagenesOmitidas++;
            if (imagen != null)
            {
                var escala = Math.Min((anchoTarjeta - 24) / imagen.PixelWidth, 158.0 / imagen.PixelHeight);
                var anchoImagen = imagen.PixelWidth * escala;
                var altoImagen = imagen.PixelHeight * escala;
                grafico.DrawImage(imagen, x + (anchoTarjeta - anchoImagen) / 2, y + (160 - altoImagen) / 2, anchoImagen, altoImagen);
            }
            else
            {
                grafico.DrawString("Sin imagen", pequeno, XBrushes.Gray, new XRect(x + 10, y + 55, anchoTarjeta - 20, 25), XStringFormats.Center);
            }

            var descripcion = producto.Descripcion ?? string.Empty;
            foreach (var (linea, lineaIndice) in PartirTexto(grafico, descripcion, texto, anchoTarjeta - 20).Take(2).Select((valor, posicion) => (valor, posicion)))
            {
                grafico.DrawString(linea, texto, negro, new XRect(x + 10, y + 163 + lineaIndice * 13, anchoTarjeta - 20, 13), XStringFormats.CenterLeft);
            }

            var etiqueta = (esChulin ? "Cod: " : "Código: ") + producto.Codigo;
            var pincelCodigo = esChulin ? new XSolidBrush(XColor.FromArgb(200, 23, 32)) : XBrushes.Black;
            grafico.DrawRectangle(pincelCodigo, x + 10, y + 198, anchoTarjeta - 20, 22);
            grafico.DrawString(Recortar(grafico, etiqueta, pequeno, anchoTarjeta - 30), pequeno, XBrushes.White, new XRect(x + 15, y + 199, anchoTarjeta - 30, 20), XStringFormats.CenterLeft);
        }

        if (esChulin)
        {
            grafico.DrawRectangle(XBrushes.Black, 0, alto - 46, ancho, 46);
            grafico.DrawString(numeroPagina.ToString(), negrita, XBrushes.White, new XRect(18, alto - 42, 40, 36), XStringFormats.CenterLeft);
            grafico.DrawString("HERRAMIENTAS DE CALIDAD", texto, XBrushes.White, new XRect(80, alto - 42, ancho - 100, 36), XStringFormats.Center);
        }
        else
        {
            var logo = ObtenerImagen(Path.Combine(_contentRoot, "images_pdf_catalog", "Ferreteria ruiz cardoza pie de pagina.jpg"), imagenes);
            if (logo != null) grafico.DrawImage(logo, 18, alto - 42, 85, 36);
            grafico.DrawString("TODO EN ARTÍCULOS FERRETEROS", texto, negro, new XRect(110, alto - 42, ancho - 180, 36), XStringFormats.Center);
            grafico.DrawString(numeroPagina.ToString(), negrita, negro, new XRect(ancho - 58, alto - 42, 40, 36), XStringFormats.CenterRight);
        }
    }

    private static XImage? ObtenerImagen(string ruta, Dictionary<string, XImage> imagenes, List<MemoryStream>? flujosImagen = null, bool optimizar = false)
    {
        if (imagenes.TryGetValue(ruta, out var existente)) return existente;
        if (!File.Exists(ruta)) return null;
        try
        {
            XImage imagen;
            if (optimizar)
            {
                using var original = Image.Load(ruta);
                if (Math.Max(original.Width, original.Height) > 360)
                {
                    original.Mutate(x => x.Resize(new ResizeOptions
                    {
                        Size = new SixLabors.ImageSharp.Size(360, 360),
                        Mode = ResizeMode.Max
                    }));
                }
                var flujo = new MemoryStream();
                original.Save(flujo, new JpegEncoder { Quality = 72 });
                flujo.Position = 0;
                imagen = XImage.FromStream(flujo);
                flujosImagen!.Add(flujo);
            }
            else
            {
                imagen = XImage.FromFile(ruta);
            }
            imagenes.Add(ruta, imagen);
            return imagen;
        }
        catch (Exception exception) when (exception is InvalidOperationException or NotSupportedException or ArgumentException or IOException or SixLabors.ImageSharp.UnknownImageFormatException or SixLabors.ImageSharp.InvalidImageContentException)
        {
            return null;
        }
    }

    private static string Recortar(XGraphics grafico, string valor, XFont fuente, double ancho)
    {
        while (valor.Length > 0 && grafico.MeasureString(valor, fuente).Width > ancho)
        {
            valor = valor[..^1];
        }
        return valor;
    }

    private static IEnumerable<string> PartirTexto(XGraphics grafico, string valor, XFont fuente, double ancho)
    {
        var linea = string.Empty;
        foreach (var palabra in valor.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidata = string.IsNullOrEmpty(linea) ? palabra : linea + " " + palabra;
            if (grafico.MeasureString(candidata, fuente).Width <= ancho)
            {
                linea = candidata;
            }
            else
            {
                if (linea.Length > 0) yield return linea;
                linea = Recortar(grafico, palabra, fuente, ancho);
            }
        }
        if (linea.Length > 0) yield return linea;
    }
}
