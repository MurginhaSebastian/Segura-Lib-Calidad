using Microsoft.AspNetCore.Http;
using SeguraLib.Services;

namespace SeguraLib.Tests;

/// <summary>HU-03 / CA-03.1 — Validación de evidencias fotográficas (CP-01 a CP-06).</summary>
public class EvidenciaValidadorTests
{
    private const string MsgSinFotos = "Debes capturar al menos una foto con la cámara como evidencia.";

    [Fact]
    [Trait("CP", "CP-01"), Trait("HU", "HU-03")]
    public void CP01_FotoJpegReal_DentroDeLimites_SeAcepta()
    {
        var errores = EvidenciaValidador.Validar(new List<IFormFile> { FotoFalsa.Jpeg() });

        Assert.Empty(errores);
    }

    [Fact]
    [Trait("CP", "CP-02"), Trait("HU", "HU-03")]
    public void CP02_ListaNull_SeRechaza()
    {
        var errores = EvidenciaValidador.Validar(null);

        Assert.Equal(new[] { MsgSinFotos }, errores);
    }

    [Fact]
    [Trait("CP", "CP-02"), Trait("HU", "HU-03")]
    public void CP02_ListaVacia_SeRechaza()
    {
        var errores = EvidenciaValidador.Validar(new List<IFormFile>());

        Assert.Equal(new[] { MsgSinFotos }, errores);
    }

    [Fact]
    [Trait("CP", "CP-03"), Trait("HU", "HU-03")]
    public void CP03_CincoFotos_SeAceptan()
    {
        var errores = EvidenciaValidador.Validar(FotoFalsa.Varias(EvidenciaValidador.MaximoFotos));

        Assert.Empty(errores);
    }

    [Fact]
    [Trait("CP", "CP-03"), Trait("HU", "HU-03")]
    public void CP03_SeisFotos_SeRechazan()
    {
        var errores = EvidenciaValidador.Validar(FotoFalsa.Varias(6));

        Assert.Equal(new[] { "Solo se permiten hasta 5 fotos por reporte." }, errores);
    }

    [Fact]
    [Trait("CP", "CP-04"), Trait("HU", "HU-03")]
    public void CP04_PngRenombradoAJpg_SeRechazaPorFirma()
    {
        var falsa = FotoFalsa.Crear("falsa.jpg", "image/jpeg", FotoFalsa.FirmaPng, 300 * 1024);

        var errores = EvidenciaValidador.Validar(new List<IFormFile> { falsa });

        Assert.Equal(new[] { "'falsa.jpg' no es una imagen JPEG real." }, errores);
    }

    [Fact]
    [Trait("CP", "CP-05"), Trait("HU", "HU-03")]
    public void CP05_ArchivoPng_SeRechazaPorFormato()
    {
        var png = FotoFalsa.Crear("captura.png", "image/png", FotoFalsa.FirmaPng, 300 * 1024);

        var errores = EvidenciaValidador.Validar(new List<IFormFile> { png });

        Assert.Equal(new[] { "'captura.png' no es válido: solo se aceptan fotos JPEG capturadas con la cámara." }, errores);
    }

    [Theory]
    [Trait("CP", "CP-05"), Trait("HU", "HU-03")]
    [InlineData("foto.jpg", "image/png")]   // extensión válida, tipo inválido
    [InlineData("foto.gif", "image/jpeg")]  // tipo válido, extensión inválida
    public void CP05_ExtensionOTipoInvalido_SeRechaza(string nombre, string contentType)
    {
        var archivo = FotoFalsa.Crear(nombre, contentType, FotoFalsa.FirmaJpeg, 1024);

        var errores = EvidenciaValidador.Validar(new List<IFormFile> { archivo });

        Assert.Single(errores);
        Assert.Contains("solo se aceptan fotos JPEG", errores[0]);
    }

    [Theory]
    [Trait("CP", "CP-05"), Trait("HU", "HU-03")]
    [InlineData("FOTO.JPG")]
    [InlineData("foto.jpeg")]
    public void CP05_ExtensionJpegEnMayusculasOLarga_SeAcepta(string nombre)
    {
        var errores = EvidenciaValidador.Validar(new List<IFormFile> { FotoFalsa.Jpeg(nombre) });

        Assert.Empty(errores);
    }

    [Fact]
    [Trait("CP", "CP-06"), Trait("HU", "HU-03")]
    public void CP06_ArchivoDeCeroBytes_SeRechaza()
    {
        var vacia = FotoFalsa.Jpeg("vacia.jpg", tamano: 0);

        var errores = EvidenciaValidador.Validar(new List<IFormFile> { vacia });

        Assert.Equal(new[] { "La foto 'vacia.jpg' está vacía." }, errores);
    }

    [Fact]
    [Trait("CP", "CP-06"), Trait("HU", "HU-03")]
    public void CP06_DiezMegasExactos_SeAcepta()
    {
        var limite = FotoFalsa.Jpeg("limite.jpg", tamano: EvidenciaValidador.TamanoMaximoBytes);

        var errores = EvidenciaValidador.Validar(new List<IFormFile> { limite });

        Assert.Empty(errores);
    }

    [Fact]
    [Trait("CP", "CP-06"), Trait("HU", "HU-03")]
    public void CP06_DiezMegasMasUnByte_SeRechaza()
    {
        var grande = FotoFalsa.Jpeg("grande.jpg", tamano: EvidenciaValidador.TamanoMaximoBytes + 1);

        var errores = EvidenciaValidador.Validar(new List<IFormFile> { grande });

        Assert.Equal(new[] { "La foto 'grande.jpg' supera el máximo de 10 MB." }, errores);
    }
}
