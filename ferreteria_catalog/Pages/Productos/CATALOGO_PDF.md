# Catalogo PDF - Base de Conocimiento

## Objetivo
Este módulo permite a usuarios `Admin` y `Colab` abrir una vista previa del catálogo y descargar el PDF generado por el servidor. `Colab` solo puede generar el catálogo de Chulín; el servidor rechaza la vista previa de Cardoza con `403`.

## Flujo actual
1. El acceso inicia desde `Pages/Productos/ProductosAdmin.cshtml`.
2. El boton `Catalogo PDF` abre `Pages/Productos/CatalogoPdf.cshtml`.
3. En esa vista se selecciona:
   - sucursal (`chulin` o `cardoza`)
   - filtro por uno o varios nombres separados por coma (`LIKE` sobre `Descripcion`, combinados con `OR`)
   - una o varias marcas; sin marcas seleccionadas se incluyen todas
   - si se incluyen todos los productos o solo los que tienen existencia
4. El formulario abre `Pages/Productos/CatalogoPdfPreview.cshtml` en una nueva pestana.
5. El usuario puede iniciar la descarga desde el formulario o desde la vista previa. La pagina de descarga muestra el estado del trabajo y ofrece el archivo cuando termina.

## Archivos involucrados
- `Pages/Productos/CatalogoPdf.cshtml`
- `Pages/Productos/CatalogoPdf.cshtml.cs`
- `Pages/Productos/CatalogoPdfPreview.cshtml`
- `Pages/Productos/CatalogoPdfPreview.cshtml.cs`
- `Pages/Productos/CatalogoPdfDescarga.cshtml`
- `Pages/Productos/CatalogoPdfDescarga.cshtml.cs`
- `Services/CatalogoPdfJobs.cs`
- `Services/CatalogoPdfGenerator.cs`
- `Services/CatalogoImagenes.cs`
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
- Las fotos de productos se reducen a un maximo de 360 px y se codifican como JPEG antes de agregarlas al PDF. Las imagenes corruptas se omiten sin cancelar toda la descarga.
- La generacion ocurre en segundo plano para que una peticion HTTP no quede abierta durante las cientos de paginas. Los archivos temporales se eliminan al iniciar otros trabajos despues de una hora.
- La vista previa muestra diez paginas de productos por bloque y carga fotos bajo demanda. Esto evita construir las 484 paginas del catalogo en una sola pestaña.
- El PDF usa imagenes de hasta 300 px con calidad JPEG 65 y libera las fotos de cada pagina al terminar de dibujarla. La pagina de espera muestra el avance.
- Para catalogos grandes, se generan partes de hasta 360 productos y luego se unen en un solo PDF. Esto limita la memoria necesaria durante el dibujo de miles de fotos.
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
- El encabezado de las paginas de productos es una franja negra continua en la vista previa y en el PDF descargado.

### Correspondencia entre vista previa y descarga

- El PDF descargado conserva la portada, la cuadricula de tres columnas y nueve productos por pagina, los separadores, los colores, el encabezado y el pie de cada sucursal.
- Las medidas del dibujo PDF se ajustan a la escala A4 de las plantillas HTML (72 puntos por pulgada frente a 96 pixeles CSS).

## Consulta de datos
`ProductoRepository.ObtenerProductosCatalogoAsync(string? termino, bool soloConExistencia, int[] marcas)`:
- filtra por las marcas seleccionadas antes de cargar los productos; una lista vacía incluye todas
- separa términos por coma, elimina espacios exteriores y entradas vacías, y aplica `LIKE` sobre `Producto.Descripcion` con coincidencia de cualquiera de los términos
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
- Las imagenes de producto se buscan una sola vez en `images/` por codigo, aceptando `.jpg`, `.jpeg` y `.png`. Si hay archivos duplicados para el mismo codigo, se usa el mas reciente.
- Si falta una imagen, se muestra `Sin imagen`; la pagina de descarga indica cuantos productos no tenian una imagen valida.

## Notas de mantenimiento
- Si cambia el layout de una sucursal, tocar solo su parcial.
- Si cambia la logica de filtros o el orden de productos, tocar primero `ObtenerProductosCatalogoAsync`.
- Si se quiere generar PDF real desde servidor en el futuro, la vista previa actual puede servir como base de HTML.
- La vista de login tiene loader visual en `Pages/Login/Login.cshtml` para indicar que el inicio de sesion esta en proceso.
