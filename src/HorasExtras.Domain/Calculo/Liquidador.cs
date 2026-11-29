using HorasExtras.Domain.Entidades;

namespace HorasExtras.Domain.Calculo;

/// <param name="HorasRedimibles">
/// Horas de descanso que equivalen a estas horas si se compensan en tiempo: cada hora vale 1 + su recargo
/// (una extra dominical nocturna al 165 % equivale a 2,65 h de descanso).
/// </param>
public record TotalCategoria(Categoria Categoria, decimal Horas, decimal Valor, decimal HorasRedimibles = 0);

/// <summary>Cómo se compensan las horas extra liquidadas: se pagan en dinero o se redimen en descanso.</summary>
public enum FormaCompensacion { Dinero, Tiempo }

/// <summary>
/// Las horas extra y recargos del periodo convertidos en tiempo de descanso, con el ponderado de cada recargo:
/// horas de descanso = suma de (horas × (1 + recargo)). Es lo mismo que dividir el valor liquidado entre el valor
/// de la hora ordinaria, pero no depende del salario (sirve aunque falte o cambie a mitad del periodo).
/// Los días se cuentan con la jornada ordinaria diaria (horas del mes / 30).
/// </summary>
public record RedencionTiempo(decimal HorasEquivalentes, decimal JornadaDiaria, decimal Dias, int DiasCompletos, decimal HorasRestantes)
{
    public static RedencionTiempo Calcular(decimal horasEquivalentes, decimal jornadaDiaria)
    {
        var horas = Math.Round(horasEquivalentes, 2);
        if (jornadaDiaria <= 0) return new(horas, 0, 0, 0, horas);
        var completos = (int)Math.Floor(horas / jornadaDiaria);
        return new(horas, Math.Round(jornadaDiaria, 2), Math.Round(horas / jornadaDiaria, 2), completos,
            Math.Round(horas - completos * jornadaDiaria, 2));
    }
}

public record DetalleDia(DateOnly Fecha, bool DominicalOFestivo, decimal HorasDiurnas, decimal HorasNocturnas,
    decimal Horas, decimal Valor, bool ExcedeLimiteDiario);

/// <summary>
/// Un registro (sesión) de la liquidación con lo que aporta al periodo: sus horas por categoría, su valor y
/// las observaciones de lo que se hizo. <see cref="Revision"/> indica si suma (aprobado) o aún no.
/// </summary>
public record DetalleRegistro(int SesionId, DateTime? InicioUtc, DateTime? FinUtc, bool EnCurso, string? Nota,
    RevisionSesion Revision, IReadOnlyList<TotalCategoria> Categorias, decimal Horas, decimal Valor);

public record ResultadoLiquidacion(
    DateOnly Desde,
    DateOnly Hasta,
    DateTime CalculadoEnUtc,
    IReadOnlyList<TotalCategoria> Totales,
    decimal HorasTotales,
    decimal ValorTotal,
    int DiasTrabajados,
    IReadOnlyList<DetalleDia> Dias,
    decimal ValorHoraActual,
    IReadOnlyList<string> Avisos,
    // Horas registradas que el administrador aún no revisa: no suman en los totales.
    decimal HorasPorAprobar = 0,
    decimal ValorPorAprobar = 0,
    // Registros que componen la liquidación (aprobados y por aprobar). Las guardadas antes de este campo no lo traen.
    IReadOnlyList<DetalleRegistro>? Registros = null,
    // Lo liquidado convertido en descanso. Las guardadas antes de este campo no lo traen.
    RedencionTiempo? Redencion = null,
    // Forma de compensación elegida al guardar (en vivo siempre llega Dinero, pero trae las dos cuentas).
    FormaCompensacion Compensacion = FormaCompensacion.Dinero);

public static class Liquidador
{
    /// <summary>Máximo legal de horas extra por día (art. 22 de la Ley 50 de 1990).</summary>
    public const decimal LimiteDiario = 2;

    /// <summary>
    /// Liquida los tramos dentro del periodo. Un tramo abierto se cuenta hasta <paramref name="ahoraUtc"/>,
    /// así se puede liquidar en cualquier momento sin finalizar la sesión.
    /// </summary>
    public static ResultadoLiquidacion Liquidar(IEnumerable<Tramo> tramos, ResolutorParametros resolutor, Periodo periodo, DateTime ahoraUtc)
    {
        var porCategoria = Enum.GetValues<Categoria>().ToDictionary(c => c, _ => (horas: 0m, valor: 0m, descanso: 0m));
        var porDia = new SortedDictionary<DateOnly, (decimal diurnas, decimal nocturnas, decimal valor)>();

        foreach (var tramo in tramos)
        {
            foreach (var trozo in ClasificadorHoras.Clasificar(tramo.InicioUtc, tramo.FinUtc ?? ahoraUtc, resolutor.Para))
            {
                if (!periodo.Contiene(trozo.Fecha)) continue;
                var p = resolutor.Para(trozo.Fecha);
                var horas = (decimal)trozo.Duracion.TotalHours;
                var factor = 1 + p.Porcentajes[trozo.Categoria] / 100m;
                var valor = horas * p.ValorHora * factor;

                var c = porCategoria[trozo.Categoria];
                porCategoria[trozo.Categoria] = (c.horas + horas, c.valor + valor, c.descanso + horas * factor);

                var d = porDia.GetValueOrDefault(trozo.Fecha);
                var nocturna = trozo.Categoria is Categoria.Nocturna or Categoria.DominicalNocturna;
                porDia[trozo.Fecha] = (d.diurnas + (nocturna ? 0 : horas), d.nocturnas + (nocturna ? horas : 0), d.valor + valor);
            }
        }

        var dias = porDia.Select(kv =>
        {
            var horas = kv.Value.diurnas + kv.Value.nocturnas;
            return new DetalleDia(kv.Key, Festivos.EsDominicalOFestivo(kv.Key), Math.Round(kv.Value.diurnas, 2),
                Math.Round(kv.Value.nocturnas, 2), Math.Round(horas, 2), Math.Round(kv.Value.valor), horas > LimiteDiario);
        }).ToList();

        var totales = porCategoria.Select(kv => new TotalCategoria(kv.Key, Math.Round(kv.Value.horas, 2), Math.Round(kv.Value.valor),
            Math.Round(kv.Value.descanso, 2))).ToList();
        var alCierre = resolutor.Para(periodo.Hasta);
        var valorHora = alCierre.ValorHora;
        var redencion = RedencionTiempo.Calcular(porCategoria.Values.Sum(v => v.descanso), alCierre.JornadaDiaria);

        var avisos = new List<string>();
        if (valorHora == 0) avisos.Add("Falta el salario mensual o un valor hora manual para calcular los valores; lo registra el administrador.");
        avisos.AddRange(dias.Where(d => d.ExcedeLimiteDiario)
            .Select(d => $"El {d.Fecha:dd/MM/yyyy} se registraron {d.Horas:0.##} h extra; la ley fija un máximo de {LimiteDiario} h diarias."));

        return new ResultadoLiquidacion(periodo.Desde, periodo.Hasta, ahoraUtc, totales,
            totales.Sum(t => t.Horas), totales.Sum(t => t.Valor), dias.Count, dias, Math.Round(valorHora), avisos,
            Redencion: redencion);
    }
}
