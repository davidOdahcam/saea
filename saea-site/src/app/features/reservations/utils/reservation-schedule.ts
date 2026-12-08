import { Building } from '@/app/features/buildings/models/building.model';
import { addDays, businessMinutesNow, businessToday, CalendarDate, compareDates, dayOfWeek, fromMinutes, sameDate, toMinutes } from '@/app/shared/utils/business-time';

/**
 * As mesmas regras que a API aplica (slot, duração, antecedência e funcionamento do dia), calculadas
 * com a política e o horário de funcionamento que ela informa, no horário de Brasília.
 */

export function openingOn(building: Building, date: CalendarDate): { opensAt: number; closesAt: number } | null {
    const hours = building.operatingHours.find((h) => h.dayOfWeek === dayOfWeek(date));
    const opensAt = hours ? toMinutes(hours.opensAt) : null;
    const closesAt = hours ? toMinutes(hours.closesAt) : null;
    return opensAt === null || closesAt === null ? null : { opensAt, closesAt };
}

export function lastBookableDay(building: Building, now: Date = new Date()): CalendarDate {
    return addDays(businessToday(now), building.policy.maxAdvanceDays);
}

export function closedWeekDays(building: Building): number[] {
    return [0, 1, 2, 3, 4, 5, 6].filter((day) => !building.operatingHours.some((h) => h.dayOfWeek === day));
}

/**
 * Hoje, só os que respeitam a antecedência mínima; no último dia aceito, só os que não passam da
 * antecedência máxima.
 */
export function startTimes(building: Building, date: CalendarDate, now: Date = new Date()): string[] {
    const opening = openingOn(building, date);
    const today = businessToday(now);
    const last = lastBookableDay(building, now);
    if (!opening || compareDates(date, today) < 0 || compareDates(date, last) > 0) return [];

    const { slotMinutes, minDurationMinutes, minAdvanceMinutes } = building.policy;
    const nowMinutes = businessMinutesNow(now);
    const startedMinute = now.getTime() % 60_000 > 0 ? 1 : 0;
    const earliest = sameDate(date, today) ? nowMinutes + startedMinute + minAdvanceMinutes : 0;
    const latest = sameDate(date, last) ? nowMinutes : Number.POSITIVE_INFINITY;

    const times: string[] = [];
    for (let start = Math.ceil(opening.opensAt / slotMinutes) * slotMinutes; start + minDurationMinutes <= opening.closesAt; start += slotMinutes) {
        if (start >= earliest && start <= latest) times.push(fromMinutes(start));
    }
    return times;
}

export function nextOpenDay(building: Building, now: Date = new Date()): CalendarDate | null {
    for (let offset = 0; offset <= building.policy.maxAdvanceDays; offset++) {
        const date = addDays(businessToday(now), offset);
        if (startTimes(building, date, now).length > 0) return date;
    }
    return null;
}

export function durations(building: Building, date: CalendarDate, start: string): number[] {
    const opening = openingOn(building, date);
    const startMinutes = toMinutes(start);
    if (!opening || startMinutes === null) return [];

    const { slotMinutes, minDurationMinutes, maxDurationMinutes } = building.policy;
    const result: number[] = [];
    for (let minutes = Math.ceil(minDurationMinutes / slotMinutes) * slotMinutes; minutes <= maxDurationMinutes && startMinutes + minutes <= opening.closesAt; minutes += slotMinutes) {
        result.push(minutes);
    }
    return result;
}

export function formatDuration(minutes: number): string {
    if (minutes < 60) return `${minutes} min`;
    const hours = Math.floor(minutes / 60);
    const rest = minutes % 60;
    if (rest > 0) return `${hours}h${rest.toString().padStart(2, '0')}`;
    return hours === 1 ? '1 hora' : `${hours} horas`;
}
