using System.ComponentModel.DataAnnotations;
using SeguraLib.Controllers;
using SeguraLib.Models;

namespace SeguraLib.Tests;

/// <summary>CP-07 (HU-06), CP-08 (HU-01) y CP-09 (HU-04).</summary>
public class IncidenteValidacionTests
{
    private static IncidenteViewModel ModeloValido() => new()
    {
        TipoIncidenteId = 1,
        ZonaId = 1,
        Titulo = "Robo al paso",
        Descripcion = "Me arrebataron el celular en la esquina.",
        Latitud = -8.1116m,
        Longitud = -79.0287m,
        FechaHoraIncidente = new DateTime(2026, 12, 2, 14, 37, 0)
    };

    private static List<ValidationResult> Validar(IncidenteViewModel vm)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(vm, new ValidationContext(vm), resultados, validateAllProperties: true);
        return resultados;
    }

    private static bool TieneErrorEn(List<ValidationResult> r, string campo) =>
        r.Any(x => x.MemberNames.Contains(campo));

    // ---------- CP-07 / HU-06 / CA-06.1 ----------

    [Fact]
    [Trait("CP", "CP-07"), Trait("HU", "HU-06")]
    public void CP07_RedondearAlMinuto_EliminaSegundosYMilisegundos()
    {
        var entrada = new DateTime(2026, 12, 2, 14, 37, 52, 845);

        var resultado = IncidentesController.RedondearAlMinuto(entrada);

        Assert.Equal(new DateTime(2026, 12, 2, 14, 37, 0), resultado);
        Assert.Equal(0, resultado.Second);
        Assert.Equal(0, resultado.Millisecond);
    }

    [Fact]
    [Trait("CP", "CP-07"), Trait("HU", "HU-06")]
    public void CP07_RedondearAlMinuto_TruncaNoRedondeaHaciaArriba()
    {
        var resultado = IncidentesController.RedondearAlMinuto(new DateTime(2026, 12, 31, 23, 59, 59, 999));

        Assert.Equal(new DateTime(2026, 12, 31, 23, 59, 0), resultado);
    }

    // ---------- CP-08 / HU-01 / CA-01.2 ----------

    [Fact]
    [Trait("CP", "CP-08"), Trait("HU", "HU-01")]
    public void CP08_ModeloCompleto_EsValido()
    {
        Assert.Empty(Validar(ModeloValido()));
    }

    [Fact]
    [Trait("CP", "CP-08"), Trait("HU", "HU-01")]
    public void CP08_CamposObligatoriosVacios_GeneranErrores()
    {
        var vm = ModeloValido();
        vm.TipoIncidenteId = null;
        vm.ZonaId = null;
        vm.Titulo = "";
        vm.Descripcion = "";

        var r = Validar(vm);

        Assert.Contains(r, x => x.ErrorMessage == "Seleccione el tipo de incidente");
        Assert.Contains(r, x => x.ErrorMessage == "Seleccione la zona");
        Assert.True(TieneErrorEn(r, nameof(vm.Titulo)));
        Assert.True(TieneErrorEn(r, nameof(vm.Descripcion)));
    }

    [Fact]
    [Trait("CP", "CP-08"), Trait("HU", "HU-01")]
    public void CP08_TituloDe151Caracteres_EsInvalido()
    {
        var vm = ModeloValido();
        vm.Titulo = new string('a', 151);

        Assert.True(TieneErrorEn(Validar(vm), nameof(vm.Titulo)));

        vm.Titulo = new string('a', 150);
        Assert.Empty(Validar(vm));
    }

    // ---------- CP-09 / HU-04 / CA-04.2 ----------

    [Fact]
    [Trait("CP", "CP-09"), Trait("HU", "HU-04")]
    public void CP09_CoordenadasFueraDeRango_SonInvalidas()
    {
        var vm = ModeloValido();
        vm.Latitud = 91m;
        vm.Longitud = -181m;

        var r = Validar(vm);

        Assert.Contains(r, x => x.ErrorMessage == "La latitud debe estar entre -90 y 90");
        Assert.Contains(r, x => x.ErrorMessage == "La longitud debe estar entre -180 y 180");
    }

    [Fact]
    [Trait("CP", "CP-09"), Trait("HU", "HU-04")]
    public void CP09_SinCoordenadas_EsInvalido()
    {
        var vm = ModeloValido();
        vm.Latitud = null;
        vm.Longitud = null;

        var r = Validar(vm);

        Assert.True(TieneErrorEn(r, nameof(vm.Latitud)));
        Assert.True(TieneErrorEn(r, nameof(vm.Longitud)));
    }

    [Theory]
    [Trait("CP", "CP-09"), Trait("HU", "HU-04")]
    [InlineData(-90, -180)]
    [InlineData(90, 180)]
    public void CP09_CoordenadasEnElLimite_SonValidas(double lat, double lng)
    {
        var vm = ModeloValido();
        vm.Latitud = (decimal)lat;
        vm.Longitud = (decimal)lng;

        Assert.Empty(Validar(vm));
    }
}
