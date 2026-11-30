export type OrderDatePreset = 'today' | 'week' | 'month' | 'custom';

export function localDateString(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

export function isValidDateRange(start: string, end: string): boolean {
  const validDate = (value: string) => /^\d{4}-\d{2}-\d{2}$/.test(value)
    && Number.isFinite(new Date(`${value}T00:00:00`).getTime())
    && localDateString(new Date(`${value}T00:00:00`)) === value;
  return validDate(start) && validDate(end) && start <= end && end < '9999-12-31';
}

export function orderDateRange(preset: OrderDatePreset, today: string, customStart: string, customEnd: string) {
  let start = new Date(`${today}T00:00:00`);
  let end = new Date(start);
  if (preset === 'week') {
    start.setDate(start.getDate() - (start.getDay() + 6) % 7);
    end = new Date(start);
    end.setDate(end.getDate() + 6);
  } else if (preset === 'month') {
    start.setDate(1);
    end = new Date(start.getFullYear(), start.getMonth() + 1, 0);
  } else if (preset === 'custom') {
    start = new Date(`${customStart}T00:00:00`);
    end = new Date(`${customEnd}T00:00:00`);
  }
  const startDate = localDateString(start);
  const endDate = localDateString(end);
  end.setDate(end.getDate() + 1);
  return { startDate, endDate, startUtc: start.toISOString(), endUtc: end.toISOString() };
}
