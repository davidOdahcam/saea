import { LIBRARY, MONDAY_9H } from '@/app/features/reservations/testing/reservation-fixtures';
import { closedWeekDays, durations, formatDuration, lastBookableDay, nextOpenDay, openingOn, startTimes } from './reservation-schedule';

describe('reservation-schedule', () => {
    it('informa o funcionamento do dia em minutos, ou null quando o edifício não abre', () => {
        expect(openingOn(LIBRARY, { year: 2026, month: 11, day: 7 })).toEqual({ opensAt: 480, closesAt: 1020 });
        expect(openingOn(LIBRARY, { year: 2026, month: 11, day: 8 })).toBeNull();
    });

    it('lista os dias da semana sem funcionamento', () => {
        expect(closedWeekDays(LIBRARY)).toEqual([0]);
    });

    it('limita o calendário pela antecedência máxima', () => {
        expect(lastBookableDay(LIBRARY, MONDAY_9H)).toEqual({ year: 2026, month: 12, day: 2 });
    });

    describe('horários de início', () => {
        const tuesday = { year: 2026, month: 11, day: 3 };

        it('vão da abertura até o último início em que cabe a duração mínima, de slot em slot', () => {
            const times = startTimes(LIBRARY, tuesday, MONDAY_9H);

            expect(times[0]).toBe('08:00');
            expect(times[1]).toBe('08:30');
            expect(times.at(-1)).toBe('19:30');
            expect(times).toHaveLength(24);
        });

        it('hoje, começam depois da antecedência mínima', () => {
            const at927 = new Date('2026-11-02T12:27:00Z');

            expect(startTimes(LIBRARY, { year: 2026, month: 11, day: 2 }, at927)[0]).toBe('10:00');
            expect(startTimes(LIBRARY, { year: 2026, month: 11, day: 2 }, MONDAY_9H)[0]).toBe('09:30');
        });

        it('contam a antecedência a partir do instante exato, com os segundos', () => {
            const monday = { year: 2026, month: 11, day: 2 };

            expect(startTimes(LIBRARY, monday, new Date('2026-11-02T12:25:00Z'))[0]).toBe('09:30');
            expect(startTimes(LIBRARY, monday, new Date('2026-11-02T12:25:30Z'))[0]).toBe('10:00');
        });

        it('no último dia aceito, não passam do horário atual', () => {
            const last = { year: 2026, month: 12, day: 2 };

            expect(startTimes(LIBRARY, last, MONDAY_9H)).toEqual(['08:00', '08:30', '09:00']);
        });

        it('respeitam o fechamento mais cedo do sábado e não existem em dias fechados ou fora da janela', () => {
            expect(startTimes(LIBRARY, { year: 2026, month: 11, day: 7 }, MONDAY_9H).at(-1)).toBe('16:30');
            expect(startTimes(LIBRARY, { year: 2026, month: 11, day: 8 }, MONDAY_9H)).toEqual([]);
            expect(startTimes(LIBRARY, { year: 2026, month: 11, day: 1 }, MONDAY_9H)).toEqual([]);
            expect(startTimes(LIBRARY, { year: 2026, month: 12, day: 3 }, MONDAY_9H)).toEqual([]);
        });
    });

    describe('durações', () => {
        const tuesday = { year: 2026, month: 11, day: 3 };

        it('vão da mínima à máxima da política, de slot em slot', () => {
            expect(durations(LIBRARY, tuesday, '10:00')).toEqual([30, 60, 90, 120]);
        });

        it('não passam do fechamento', () => {
            expect(durations(LIBRARY, tuesday, '19:00')).toEqual([30, 60]);
            expect(durations(LIBRARY, { year: 2026, month: 11, day: 7 }, '16:30')).toEqual([30]);
        });

        it('são exibidas de forma legível', () => {
            expect([30, 60, 90, 120].map(formatDuration)).toEqual(['30 min', '1 hora', '1h30', '2 horas']);
        });
    });

    describe('próximo dia aberto', () => {
        it('é hoje quando ainda há horário de início', () => {
            expect(nextOpenDay(LIBRARY, MONDAY_9H)).toEqual({ year: 2026, month: 11, day: 2 });
        });

        it('é o dia seguinte quando já passou do último início possível', () => {
            const mondayNight = new Date('2026-11-02T22:40:00Z');
            expect(nextOpenDay(LIBRARY, mondayNight)).toEqual({ year: 2026, month: 11, day: 3 });
        });

        it('pula os dias em que o edifício não abre', () => {
            const saturdayEvening = new Date('2026-11-07T20:00:00Z');
            expect(nextOpenDay(LIBRARY, saturdayEvening)).toEqual({ year: 2026, month: 11, day: 9 });
        });

        it('não existe quando o edifício não tem horário de funcionamento', () => {
            expect(nextOpenDay({ ...LIBRARY, operatingHours: [] }, MONDAY_9H)).toBeNull();
        });
    });
});
