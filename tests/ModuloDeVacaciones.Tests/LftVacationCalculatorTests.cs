using ModuloDeVacaciones.Web.Domain.Services;
using Xunit;

namespace ModuloDeVacaciones.Tests;

public class LftVacationCalculatorTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 12)]
    [InlineData(2, 14)]
    [InlineData(3, 16)]
    [InlineData(4, 18)]
    [InlineData(5, 20)]
    [InlineData(6, 22)]
    [InlineData(7, 22)]
    [InlineData(10, 22)]
    [InlineData(11, 24)]
    [InlineData(15, 24)]
    [InlineData(16, 26)]
    [InlineData(20, 26)]
    [InlineData(21, 28)]
    public void CalcularDiasPorLey_CumpleTablaVacacionesDignasLFT(int aniosAntiguedad, int diasEsperados)
    {
        var resultado = LftVacationCalculator.CalcularDiasPorLey(aniosAntiguedad);
        Assert.Equal(diasEsperados, resultado);
    }

    [Fact]
    public void CalcularDiasPorLey_ReingresoReiniciaAntiguedad()
    {
        var fechaReferencia = new DateOnly(2026, 12, 21);
        var fechaIngresoEfectivaReingreso = new DateOnly(2025, 6, 1); // 1 año completo de reingreso

        var anios = LftVacationCalculator.CalcularAniosAntiguedad(fechaIngresoEfectivaReingreso, fechaReferencia);
        var dias = LftVacationCalculator.CalcularDiasPorLey(fechaIngresoEfectivaReingreso, fechaReferencia);

        Assert.Equal(1, anios);
        Assert.Equal(12, dias);
    }

    [Fact]
    public void CalcularProximoAniversario_AnioBisiesto_NoLanzaExcepcion()
    {
        var ingresoBisiesto = new DateOnly(2024, 2, 29);
        var referencia = new DateOnly(2026, 3, 1);

        var proximo = LftVacationCalculator.CalcularProximoAniversario(ingresoBisiesto, referencia);

        Assert.Equal(new DateOnly(2027, 2, 28), proximo);
    }

    [Fact]
    public void CalcularDiasDisponibles_RestaTomadosSinSerNegativo()
    {
        Assert.Equal(9, LftVacationCalculator.CalcularDiasDisponibles(14, 5));
        Assert.Equal(0, LftVacationCalculator.CalcularDiasDisponibles(12, 15));
    }
}
