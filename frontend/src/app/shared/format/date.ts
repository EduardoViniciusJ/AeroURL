const dateTime = new Intl.DateTimeFormat('pt-BR', {
  day: '2-digit',
  month: '2-digit',
  year: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
});

const count = new Intl.NumberFormat('pt-BR');

export function formatDateTime(value: Date): string {
  return dateTime.format(value);
}

export function formatClicks(value: number): string {
  return value === 1 ? '1 clique' : `${count.format(value)} cliques`;
}
