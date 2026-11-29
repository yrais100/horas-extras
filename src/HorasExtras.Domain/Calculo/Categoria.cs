namespace HorasExtras.Domain.Calculo;

public enum Categoria { Diurna, Nocturna, DominicalDiurna, DominicalNocturna }

/// <summary>Trozo homogéneo de tiempo: un solo día local y una sola categoría.</summary>
public record Trozo(DateOnly Fecha, Categoria Categoria, TimeSpan Duracion);

/// <summary>Parámetros que aplican a un día concreto.</summary>
/// <param name="HorasMensuales">Horas ordinarias del mes (divisor del salario); de ahí sale la jornada diaria.</param>
public record ParametrosDia(TimeOnly InicioNocturno, TimeOnly FinNocturno, decimal ValorHora,
    IReadOnlyDictionary<Categoria, decimal> Porcentajes, decimal HorasMensuales = 0)
{
    /// <summary>Jornada ordinaria de un día: horas del mes / 30 (con 42 h semanales son 7 h).</summary>
    public decimal JornadaDiaria => HorasMensuales / 30m;
}
