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

    public MemoryStream Generar(string sucursal, IReadOnlyList<ProductoDTO> productos, Action<int, int>? progreso = null, int primeraPaginaProducto = 0, bool incluirPortada = true)
    {
        using var documento = new PdfDocument();
        documento.Info.Title = sucursal == "chulin" ? "Catálogo Ferretería Chulín" : "Catálogo Ferretería Ruiz Cardoza";
        var imagenes = new Dictionary<string, XImage>(StringComparer.OrdinalIgnoreCase);
        var imagenesProductos = new CatalogoImagenes(_contentRoot);

        try
        {
            if (incluirPortada)
            {
                var portada = sucursal == "chulin" ? "PORTADA CHULIN 02.jpg.jpeg" : "PORTADA FERRETERUA RUZ CARDOZA.jpg.jpeg";
                var paginaPortada = documento.AddPage();
                paginaPortada.Size = PdfSharp.PageSize.A4;
                using var grafico = XGraphics.FromPdfPage(paginaPortada);
                var imagen = ObtenerImagen(Path.Combine(_contentRoot, "images_pdf_catalog", portada), imagenes);
                if (imagen == null) throw new FileNotFoundException("No se encontró la portada del catálogo.", portada);
                grafico.DrawImage(imagen, 0, 0, paginaPortada.Width.Point, paginaPortada.Height.Point);
            }

            var totalPaginas = Math.Max(1, (productos.Count + 8) / 9);
            for (var indicePagina = 0; indicePagina < totalPaginas; indicePagina++)
            {
                var pagina = documento.AddPage();
                pagina.Size = PdfSharp.PageSize.A4;
                var imagenesPagina = new Dictionary<string, XImage>(StringComparer.OrdinalIgnoreCase);
                var flujosPagina = new List<MemoryStream>();
                try
                {
                    using var grafico = XGraphics.FromPdfPage(pagina);
                    DibujarPagina(grafico, pagina, sucursal, productos.Skip(indicePagina * 9).Take(9).ToList(), primeraPaginaProducto + indicePagina + 2, imagenes, imagenesPagina, flujosPagina, imagenesProductos);
                }
                finally
                {
                    foreach (var imagen in imagenesPagina.Values) imagen.Dispose();
                    foreach (var flujo in flujosPagina) flujo.Dispose();
                }
                progreso?.Invoke(indicePagina + 1, totalPaginas);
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
        }
    }

    private void DibujarPagina(XGraphics grafico, PdfPage pagina, string sucursal, IReadOnlyList<ProductoDTO> productos, int numeroPagina, Dictionary<string, XImage> imagenes, Dictionary<string, XImage> imagenesPagina, List<MemoryStream> flujosPagina, CatalogoImagenes imagenesProductos)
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
        var tituloProducto = new XFont("Noto Sans", 9.5, XFontStyleEx.Bold);
        var texto = new XFont("Noto Sans", 9, XFontStyleEx.Regular);
        var pequeno = new XFont("Noto Sans", 8.5, XFontStyleEx.Bold);
        var negro = XBrushes.Black;

        if (esChulin)
        {
            var fuenteSucursal = new XFont("Noto Sans", 17.5, XFontStyleEx.Bold);
            grafico.DrawString("FERRETERÍA CHULÍN", fuenteSucursal, new XSolidBrush(XColor.FromArgb(100, 100, 100)), new XRect(13.5, 10.5, 340, 31), XStringFormats.CenterLeft);
            grafico.DrawString("FERRETERÍA CHULÍN", fuenteSucursal, new XSolidBrush(XColor.FromArgb(215, 220, 223)), new XRect(12, 9, 340, 31), XStringFormats.CenterLeft);
            grafico.DrawRectangle(XBrushes.Black, ancho - 205, 9, 193, 30);
            grafico.DrawString(Recortar(grafico, tituloMarca, negrita, 177), negrita, XBrushes.White, new XRect(ancho - 197, 11, 177, 26), XStringFormats.CenterRight);
        }
        else
        {
            grafico.DrawRectangle(XBrushes.Black, 0, 0, ancho, 48);
            grafico.DrawString("FERRETERÍA RUIZ CARDOZA", negrita, XBrushes.White, new XRect(12, 8, 270, 32), XStringFormats.CenterLeft);
            grafico.DrawString(Recortar(grafico, tituloMarca, negrita, 270), negrita, XBrushes.White, new XRect(ancho - 282, 8, 270, 32), XStringFormats.CenterRight);
        }

        if (productos.Count == 0)
        {
            grafico.DrawString("No hay productos para este filtro", negrita, negro, new XRect(40, 170, ancho - 80, 40), XStringFormats.Center);
        }

        var anchoTarjeta = (ancho - 24) / 3;
        for (var indice = 0; indice < productos.Count; indice++)
        {
            var producto = productos[indice];
            var columna = indice % 3;
            var fila = indice / 3;
            var x = 12 + columna * anchoTarjeta;
            var y = 48 + fila * 247.5;
            var borde = esChulin ? new XPen(XColor.FromArgb(185, 110, 65), 0.7) { DashStyle = XDashStyle.Dash } : new XPen(XColor.FromArgb(230, 230, 230), 0.7);
            if (columna < 2) grafico.DrawLine(borde, x + anchoTarjeta, y, x + anchoTarjeta, y + 247.5);
            if (fila < 2) grafico.DrawLine(borde, x, y + 247.5, x + anchoTarjeta, y + 247.5);

            var rutaImagen = imagenesProductos.RutaPara(producto.Codigo);
            var imagen = rutaImagen == null ? null : ObtenerImagen(rutaImagen, imagenesPagina, flujosPagina, optimizar: true);
            if (imagen == null) ImagenesOmitidas++;
            if (imagen != null)
            {
                var escala = Math.Min((anchoTarjeta - 18) / imagen.PixelWidth, 118.5 / imagen.PixelHeight);
                var anchoImagen = imagen.PixelWidth * escala;
                var altoImagen = imagen.PixelHeight * escala;
                grafico.DrawImage(imagen, x + (anchoTarjeta - anchoImagen) / 2, y + 8 + (118.5 - altoImagen) / 2, anchoImagen, altoImagen);
            }
            else
            {
                grafico.DrawString("Sin imagen", pequeno, XBrushes.Gray, new XRect(x + 9, y + 55, anchoTarjeta - 18, 25), XStringFormats.Center);
            }

            var descripcion = producto.Descripcion ?? string.Empty;
            foreach (var (linea, lineaIndice) in PartirTexto(grafico, descripcion, tituloProducto, anchoTarjeta - 18).Take(3).Select((valor, posicion) => (valor, posicion)))
            {
                grafico.DrawString(linea, tituloProducto, negro, new XRect(x + 9, y + 134 + lineaIndice * 12, anchoTarjeta - 18, 12), XStringFormats.CenterLeft);
            }

            var etiqueta = (esChulin ? "Cod: " : "Código: ") + producto.Codigo;
            var pincelCodigo = esChulin ? new XSolidBrush(XColor.FromArgb(200, 23, 32)) : XBrushes.Black;
            var etiquetaVisible = Recortar(grafico, etiqueta, pequeno, anchoTarjeta - 30);
            var anchoCodigo = grafico.MeasureString(etiquetaVisible, pequeno).Width + 12;
            if (esChulin)
            {
                grafico.DrawRectangle(pincelCodigo, x + 9, y + 173, anchoCodigo, 17);
            }
            else
            {
                grafico.DrawRoundedRectangle(pincelCodigo, x + 9, y + 173, anchoCodigo, 17, 8, 8);
            }
            grafico.DrawString(etiquetaVisible, pequeno, XBrushes.White, new XRect(x + 15, y + 174, anchoCodigo - 12, 15), XStringFormats.CenterLeft);
        }

        if (esChulin)
        {
            grafico.DrawRectangle(XBrushes.Black, 0, alto - 40.5, ancho, 40.5);
            grafico.DrawRectangle(XBrushes.White, 12, alto - 32, 24, 24);
            grafico.DrawString(numeroPagina.ToString(), negrita, new XSolidBrush(XColor.FromArgb(47, 79, 135)), new XRect(12, alto - 32, 24, 24), XStringFormats.Center);
            grafico.DrawString("HERRAMIENTAS DE CALIDAD", pequeno, XBrushes.White, new XRect(48, alto - 35, 235, 30), XStringFormats.CenterLeft);
            grafico.DrawString("Herramientas manuales, inalámbricas y eléctricas.", texto, XBrushes.White, new XRect(310, alto - 36, ancho - 322, 15), XStringFormats.CenterRight);
            grafico.DrawString("Accesorios para baños, cocinas y mucho más.", texto, XBrushes.White, new XRect(310, alto - 22, ancho - 322, 15), XStringFormats.CenterRight);
        }
        else
        {
            var logo = ObtenerImagen(Path.Combine(_contentRoot, "images_pdf_catalog", "Ferreteria ruiz cardoza pie de pagina.jpg"), imagenes);
            grafico.DrawLine(new XPen(XColor.FromArgb(236, 236, 236), 0.7), 0, alto - 40.5, ancho, alto - 40.5);
            if (logo != null) grafico.DrawImage(logo, 12, alto - 36, 61.5, 31.5);
            grafico.DrawString("TODO EN ARTÍCULOS FERRETEROS", pequeno, negro, new XRect(82, alto - 35, 280, 30), XStringFormats.Center);
            grafico.DrawString(numeroPagina.ToString(), negrita, new XSolidBrush(XColor.FromArgb(41, 66, 99)), new XRect(385, alto - 35, 28, 30), XStringFormats.Center);
            grafico.DrawString("Servicio y Calidad", texto, new XSolidBrush(XColor.FromArgb(53, 96, 104)), new XRect(423, alto - 35, ancho - 435, 30), XStringFormats.CenterRight);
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
                if (Math.Max(original.Width, original.Height) > 300)
                {
                    original.Mutate(x => x.Resize(new ResizeOptions
                    {
                        Size = new SixLabors.ImageSharp.Size(300, 300),
                        Mode = ResizeMode.Max
                    }));
                }
                var flujo = new MemoryStream();
                original.Save(flujo, new JpegEncoder { Quality = 65 });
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
