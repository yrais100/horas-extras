// Tipos de la API REST de HorasExtras.Web (ver src/HorasExtras.Application/Dtos.cs y Domain/Calculo/Liquidador.cs).
// Las fechas sin hora llegan como "2026-10-01", las horas como "19:00:00" y los instantes en UTC ISO 8601.

export type EstadoSesion = 'EnCurso' | 'Pausada' | 'Finalizada';
export type Categoria = 'Diurna' | 'Nocturna' | 'DominicalDiurna' | 'DominicalNocturna';
export type ModoRecargos = 'Ley' | 'Manual';
/** Solo las horas aprobadas por el administrador suman en la liquidación. */
export type Revision = 'Pendiente' | 'Aprobada' | 'Rechazada';
export type EstadoUsuario = 'Pendiente' | 'Activo' | 'Inactivo';

/** Fecha local de Colombia, "AAAA-MM-DD". */
export type Fecha = string;

export interface Tokens {
  tokenType: string;
  accessToken: string;
  expiresIn: number;
  refreshToken: string;
}

export interface Tramo {
  inicioUtc: string;
  finUtc: string | null;
}

export interface Sesion {
  id: number;
  estado: EstadoSesion;
  nota: string | null;
  inicioUtc: string | null;
  finUtc: string | null;
  segundosAcumulados: number;
  tramos: Tramo[];
  revision: Revision;
  /** Motivo del rechazo, escrito por el administrador. */
  comentarioRevision: string | null;
  revisadaEnUtc: string | null;
}

export interface RegistroPorHoras {
  fecha: Fecha;
  horas: number;
  /** "18:00:00"; si se omite, el servidor asume las 6:00 p. m. */
  horaInicio?: string | null;
  /** Observaciones: qué se hizo durante ese tiempo. */
  nota?: string | null;
}

export interface Festivo {
  fecha: Fecha;
  nombre: string;
}

export interface TotalCategoria {
  categoria: Categoria;
  horas: number;
  valor: number;
  /** Horas de descanso que valen estas horas si se redimen en tiempo (horas × (1 + recargo)). */
  horasRedimibles?: number;
}

/** Cómo se compensan las horas liquidadas. */
export type FormaCompensacion = 'Dinero' | 'Tiempo';

/** Lo liquidado convertido en descanso, con el ponderado de cada recargo. */
export interface RedencionTiempo {
  horasEquivalentes: number;
  /** Jornada ordinaria diaria (horas del mes / 30). */
  jornadaDiaria: number;
  dias: number;
  diasCompletos: number;
  horasRestantes: number;
}

export interface DetalleDia {
  fecha: Fecha;
  dominicalOFestivo: boolean;
  horasDiurnas: number;
  horasNocturnas: number;
  horas: number;
  valor: number;
  excedeLimiteDiario: boolean;
}

export interface Liquidacion {
  desde: Fecha;
  hasta: Fecha;
  calculadoEnUtc: string;
  totales: TotalCategoria[];
  horasTotales: number;
  valorTotal: number;
  diasTrabajados: number;
  dias: DetalleDia[];
  valorHoraActual: number;
  avisos: string[];
  /** Horas registradas que el administrador aún no revisa; no suman en los totales. */
  horasPorAprobar?: number;
  valorPorAprobar?: number;
  /** Las guardadas antes de esta opción no lo traen. */
  redencion?: RedencionTiempo | null;
  compensacion?: FormaCompensacion;
}

export interface LiquidacionGuardada {
  id: number;
  desde: Fecha;
  hasta: Fecha;
  creadaEnUtc: string;
  horasTotales: number;
  valorTotal: number;
}

export interface Salario {
  id: number;
  vigenteDesde: Fecha;
  salarioMensual: number;
  valorHoraManual: number | null;
}

export interface SalarioInput {
  vigenteDesde: Fecha;
  salarioMensual: number;
  valorHoraManual: number | null;
}

export interface Recargos {
  modo: ModoRecargos;
  inicioNocturno: string;
  finNocturno: string;
  horasMensuales: number;
  pctExtraDiurna: number;
  pctExtraNocturna: number;
  pctExtraDominicalDiurna: number;
  pctExtraDominicalNocturna: number;
}

export interface ValoresLey {
  inicioNocturno: string;
  finNocturno: string;
  jornadaSemanal: number;
  horasMensuales: number;
  pctDominical: number;
  pctExtraDiurna: number;
  pctExtraNocturna: number;
  pctExtraDominicalDiurna: number;
  pctExtraDominicalNocturna: number;
}

export interface Periodo {
  desde: Fecha;
  hasta: Fecha;
}

export interface Cuenta {
  id: string;
  email: string | null;
  nombre: string | null;
  estado: EstadoUsuario;
  esAdmin: boolean;
}

/** Fila de la lista de usuarios del administrador (quincena actual). */
export interface UsuarioAdmin {
  id: string;
  email: string | null;
  nombre: string | null;
  estado: EstadoUsuario;
  esAdmin: boolean;
  horasQuincena: number;
  valorQuincena: number;
  diasTrabajados: number;
  horasPorAprobar: number;
}

/** Sesión de cualquier usuario en la bandeja de revisión. */
export interface SesionUsuario {
  usuarioId: string;
  email: string | null;
  nombre: string | null;
  sesion: Sesion;
}
