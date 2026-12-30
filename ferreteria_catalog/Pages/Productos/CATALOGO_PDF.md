# Catalogo PDF - Base de Conocimiento

## Objetivo
Este modulo permite a usuarios `Admin` y `Colab` generar un catalogo de productos, abrir una vista previa en una pestana nueva y desde ahi usar `Guardar como PDF` del navegador. `Colab` solo puede generar el catalogo de Chulin; el servidor rechaza la vista previa de Cardoza con `403`.

## Flujo actual
1. El acceso inicia desde `Pages/Productos/ProductosAdmin.cshtml`.
2. El boton `Catalogo PDF` abre `Pages/Productos/CatalogoPdf.cshtml`.
3. En esa vista se selecciona:
   - sucursal (`chulin` o `cardoza`)
   - filtro por nombre (`LIKE` sobre `Descripcion`)
   - si se incluyen todos los productos o solo los que tienen existencia
4. El formulario abre `Pages/Productos/CatalogoPdfPreview.cshtml` en una nueva pestana.
5. El usuario puede descargar el PDF directamente desde el formulario o desde la vista previa.

## Archivos involucrados
- `Pages/Productos/CatalogoPdf.cshtml`
- `Pages/Productos/CatalogoPdf.cshtml.cs`
- `Pages/Productos/CatalogoPdfPreview.cshtml`
- `Pages/Productos/CatalogoPdfPreview.cshtml.cs`
- `Pages/Productos/_CatalogoPdfChulin.cshtml`
- `Pages/Productos/_CatalogoPdfCardoza.cshtml`
- `Repositories/IProductoRepository.cs`
- `Repositories/ProductoRepository.cs`
- `Services/IProductoService.cs`
- `Services/ProductoService.cs`

## Decisiones de implementacion
- Se mantuvo una vista previa separada antes de descargar PDF.
- La descarga genera un archivo PDF binario en el servidor con PDFsharp 6.2.4; el telefono ya no depende de `window.print()`.
- La portada y los productos se incluyen en paginas A4. La fuente Noto Sans se distribuye con la aplicacion para que el PDF funcione tambien en Linux.
- Se usan dos plantillas distintas por sucursal porque el layout puede variar.
- Cada sucursal usa una imagen de portada completa en formato A4 antes de las paginas de productos.
- El encabezado y el pie de ambas sucursales se reconstruyen con HTML/CSS e incorporan los nuevos JPG de marca.
- La consulta del catalogo ordena por `Marca`, luego por `Descripcion`, y despues por `ProductoId`.
- La paginacion del catalogo se arma por grupos de marca y usa `9` productos por pagina en ambas sucursales.
- La portada empieza en pagina 1; cada hoja siguiente muestra su numero en el pie.
- Las tarjetas del catalogo ya no muestran existencia.
- Las fotos de producto se muestran mas grandes que en la version inicial.
- El fondo general del catalogo es blanco.

## Detalles por sucursal
### Chulin
- Plantilla: `_CatalogoPdfChulin.cshtml`
- Portada propia con estilo rojo, visual de referencia y copy comercial.
- Encabezado blanco con la imagen de marca y pie rojo como en la referencia.
- La marca actual se muestra en el bloque derecho del encabezado.
- Usa separaciones punteadas entre productos.

### Cardoza
- Plantilla: `_CatalogoPdfCardoza.cshtml`
- Portada propia con logos nuevos y visual de referencia.
- Encabezado blanco y negro, codigos negros y pie blanco con el grafico naranja de la referencia.
- La marca actual se muestra en el bloque derecho del encabezado.
- No usa separaciones punteadas.

## Consulta de datos
`ProductoRepository.ObtenerProductosCatalogoAsync(string? termino, bool soloConExistencia)`:
- aplica `LIKE` sobre `Producto.Descripcion`
- si `soloConExistencia` es `true`, filtra `Stock > 0`
- proyecta a `ProductoDTO`
- ordena por marca para que el render por paginas agrupe correctamente

## Imagenes y assets
- Las imagenes de branding y referencia estan en `ferreteria_catalog/images_pdf_catalog/`.
- Assets de marca:
  - `Ferreteria chulin encabezado.jpg`
  - `Ferreteria chulin logo.jpg`
  - `Ferreteria chulin referencia.jpg` (guia visual)
  - `Ferreteria ruiz cardoza logo.jpg`
  - `Ferreteria ruiz cardoza pie de pagina.jpg`
  - `Ferreteria ruiz cardoza referencia.jpg` (guia visual)
  - `PORTADA CHULIN 02.jpg.jpeg` (portada completa Chulin)
  - `PORTADA FERRETERUA RUZ CARDOZA.jpg.jpeg` (portada completa Cardoza)
- Las imagenes de producto se leen desde `/images/{codigo}.jpg`.
- Si una imagen no existe, la plantilla usa `/images/folder.png`.

## Notas de mantenimiento
- Si cambia el layout de una sucursal, tocar solo su parcial.
- Si cambia la logica de filtros o el orden de productos, tocar primero `ObtenerProductosCatalogoAsync`.
- Si se quiere generar PDF real desde servidor en el futuro, la vista previa actual puede servir como base de HTML.
- La vista de login tiene loader visual en `Pages/Login/Login.cshtml` para indicar que el inicio de sesion esta en proceso.
