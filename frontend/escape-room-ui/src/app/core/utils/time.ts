/**
 * Часові утиліти (спільні для HUD-панелі та ігрового екрана).
 * Винесено з app.ts у частині B Етапу 3 (крок 3.2).
 */

/** Форматування цілих секунд у MM:SS (напр. 185 → '03:05'). */
export function formatMMSS(totalSeconds: number): string {
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}
