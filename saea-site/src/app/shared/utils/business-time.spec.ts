import { addDays, businessMinutesNow, businessTimeOf, businessToday, dayOfWeek, fromMinutes, toMinutes, toUtc } from './business-time';

describe('business-time', () => {
    it('converte dia e hora de Brasília para o instante UTC', () => {
        expect(toUtc({ year: 2026, month: 10, day: 30 }, '08:00').toISOString()).toBe('2026-10-30T11:00:00.000Z');
        expect(toUtc({ year: 2026, month: 10, day: 30 }, '22:30').toISOString()).toBe('2026-10-31T01:30:00.000Z');
    });

    it('mostra a hora de um instante no horário de Brasília', () => {
        expect(businessTimeOf('2026-11-03T12:45:00Z')).toBe('09:45');
        expect(businessTimeOf(new Date('2026-11-03T02:10:00Z'))).toBe('23:10');
    });

    it('calcula o dia atual em Brasília, que pode ser anterior ao dia em UTC', () => {
        expect(businessToday(new Date('2026-10-31T01:30:00Z'))).toEqual({ year: 2026, month: 10, day: 30 });
        expect(businessToday(new Date('2026-10-31T03:00:00Z'))).toEqual({ year: 2026, month: 10, day: 31 });
    });

    it('calcula os minutos desde a meia-noite em Brasília', () => {
        expect(businessMinutesNow(new Date('2026-10-30T11:15:00Z'))).toBe(8 * 60 + 15);
        expect(businessMinutesNow(new Date('2026-10-31T01:30:00Z'))).toBe(22 * 60 + 30);
    });

    it('calcula o dia da semana e soma dias atravessando o mês', () => {
        expect(dayOfWeek({ year: 2026, month: 10, day: 30 })).toBe(5);
        expect(addDays({ year: 2026, month: 10, day: 30 }, 3)).toEqual({ year: 2026, month: 11, day: 2 });
    });

    it('converte horários entre texto e minutos', () => {
        expect(toMinutes('08:30')).toBe(510);
        expect(toMinutes('8:30')).toBeNull();
        expect(fromMinutes(510)).toBe('08:30');
        expect(fromMinutes(1200)).toBe('20:00');
    });
});
