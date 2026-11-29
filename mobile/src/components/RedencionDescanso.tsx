import { StyleSheet, Text, View } from 'react-native';
import { dias, factor, horas, nombreCategoria } from '../lib/formato';
import type { RedencionTiempo, TotalCategoria } from '../lib/tipos';
import { colores, Suave } from './ui';

/** Las horas liquidadas convertidas en descanso: cada categoría con su ponderado (1 + recargo). */
export function RedencionDescanso({ redencion, totales }: { redencion: RedencionTiempo; totales: TotalCategoria[] }) {
  const conHoras = totales.filter((t) => t.horas > 0);
  return (
    <View style={{ gap: 6 }}>
      <View style={e.total}>
        <Text style={e.etiqueta}>Tiempo a redimir en descanso</Text>
        <Text style={e.valor}>{horas(redencion.horasEquivalentes)}</Text>
        <Text style={e.detalle}>{dias(redencion)}</Text>
      </View>
      {conHoras.length === 0 ? <Suave>Sin horas aprobadas para redimir.</Suave> : null}
      {conHoras.map((t) => (
        <View key={t.categoria} style={e.fila}>
          <Text style={[e.detalle, { flex: 1 }]}>{nombreCategoria(t.categoria)}</Text>
          <Suave>
            {horas(t.horas)} × {factor(t)} ={' '}
          </Suave>
          <Text style={e.fuerte}>{horas(t.horasRedimibles ?? 0)}</Text>
        </View>
      ))}
      <Suave>
        Cada hora extra vale 1 hora de descanso más su recargo. Los días se cuentan con la jornada ordinaria de{' '}
        {horas(redencion.jornadaDiaria)} diarias.
      </Suave>
    </View>
  );
}

const e = StyleSheet.create({
  total: { backgroundColor: '#e3f1e9', borderRadius: 10, padding: 10, gap: 2 },
  etiqueta: { fontSize: 12, color: colores.suave },
  valor: { fontSize: 18, fontWeight: '700', color: colores.texto },
  detalle: { fontSize: 13, color: colores.texto },
  fuerte: { fontSize: 13, fontWeight: '700', color: colores.texto },
  fila: {
    flexDirection: 'row',
    alignItems: 'center',
    paddingVertical: 4,
    borderTopWidth: StyleSheet.hairlineWidth,
    borderTopColor: colores.borde,
  },
});
