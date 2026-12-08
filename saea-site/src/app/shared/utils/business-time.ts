/**
 * A API grava e devolve instantes em UTC; as regras de calendário (horário de funcionamento, slots,
 * "hoje") valem no horário de Brasília, que não tem horário de verão desde 2019 e, portanto, fica
 * sempre 3 horas atrás do UTC. Estas funções não dependem do fuso configurado no navegador.
 */

export const BUSINESS_TIMEZONE_OFFSET = '-0300';

const OFFSET_MINUTES = -180;
const MINUTES_PER_DAY = 24 * 60;

/** Mês de 1 a 12. */
export interface CalendarDate {
    year: number;
    month: number;
    day: number;
}

/** O seletor de data devolve a meia-noite local do dia escolhido. */
export function calendarDateFromPicker(date: Date): CalendarDate {
    return { year: date.getFullYear(), month: date.getMonth() + 1, day: date.getDate() };
}

export function toPickerDate(date: CalendarDate): Date {
    return new Date(date.year, date.month - 1, date.day);
}

export function businessToday(now: Date = new Date()): CalendarDate {
    const shifted = new Date(now.getTime() + OFFSET_MINUTES * 60_000);
    return { year: shifted.getUTCFullYear(), month: shifted.getUTCMonth() + 1, day: shifted.getUTCDate() };
}

export function businessMinutesNow(now: Date = new Date()): number {
    const total = Math.floor(now.getTime() / 60_000) + OFFSET_MINUTES;
    return ((total % MINUTES_PER_DAY) + MINUTES_PER_DAY) % MINUTES_PER_DAY;
}

export function toUtc(date: CalendarDate, time: string): Date {
    const minutes = toMinutes(time);
    if (minutes === null) throw new Error(`Horário inválido: ${time}`);
    return new Date(Date.UTC(date.year, date.month - 1, date.day, 0, minutes - OFFSET_MINUTES));
}

export function dayOfWeek(date: CalendarDate): number {
    return new Date(Date.UTC(date.year, date.month - 1, date.day)).getUTCDay();
}

export function addDays(date: CalendarDate, days: number): CalendarDate {
    const result = new Date(Date.UTC(date.year, date.month - 1, date.day + days));
    return { year: result.getUTCFullYear(), month: result.getUTCMonth() + 1, day: result.getUTCDate() };
}

export function sameDate(a: CalendarDate, b: CalendarDate): boolean {
    return a.year === b.year && a.month === b.month && a.day === b.day;
}

export function compareDates(a: CalendarDate, b: CalendarDate): number {
    return Date.UTC(a.year, a.month - 1, a.day) - Date.UTC(b.year, b.month - 1, b.day);
}

export function toMinutes(time: string): number | null {
    const match = /^(\d{2}):(\d{2})$/.exec(time);
    if (!match) return null;
    const hours = Number(match[1]);
    const minutes = Number(match[2]);
    return hours > 24 || minutes > 59 ? null : hours * 60 + minutes;
}

export function fromMinutes(total: number): string {
    const hours = Math.floor(total / 60)
        .toString()
        .padStart(2, '0');
    const minutes = (total % 60).toString().padStart(2, '0');
    return `${hours}:${minutes}`;
}

export function businessTimeOf(instant: string | Date): string {
    return fromMinutes(businessMinutesNow(new Date(instant)));
}
