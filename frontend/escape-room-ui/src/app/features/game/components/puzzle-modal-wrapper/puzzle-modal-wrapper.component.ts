import { DOCUMENT } from '@angular/common';
import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  OnDestroy,
  OnInit,
  inject,
  input,
  output,
  viewChild,
} from '@angular/core';

/**
 * Модальна обгортка (крок 3.4 Етапу 3): backdrop, картка по центру, заголовок,
 * кнопка ✕, закриття по Esc, фокус-пастка (при відкритті — фокус на перший
 * інтерактивний елемент; при закритті — повернення фокуса елементу, який
 * відкрив модалку), <ng-content> та вихід (closed).
 * Реальні модалки загадок — Етапи 4–6.
 */
@Component({
  selector: 'app-puzzle-modal-wrapper',
  templateUrl: './puzzle-modal-wrapper.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PuzzleModalWrapperComponent implements OnInit, AfterViewInit, OnDestroy {
  /** Заголовок модалки (вхід). */
  readonly title = input.required<string>();

  /** Вихід при закритті модалки (Esc або кнопка ✕). */
  readonly closed = output<void>();

  private readonly document = inject(DOCUMENT);
  private readonly dialog = viewChild.required<ElementRef<HTMLDivElement>>('dialog');

  /** Елемент, який мав фокус до відкриття модалки (для повернення при закритті). */
  private previousFocus: HTMLElement | null = null;

  ngOnInit(): void {
    // Фокус-пастка: запам'ятовуємо попередній фокус ДО рендеринга модалки
    // (зараз це хотспот сцени або кнопка-тригер, що її відкрив).
    const active = this.document.activeElement;
    this.previousFocus = active instanceof HTMLElement ? active : null;
  }

  ngAfterViewInit(): void {
    // Фокус-пастка: при відкритті — фокус на перший інтерактивний елемент.
    const [first] = this.getFocusableElements();
    (first ?? this.dialog().nativeElement).focus();
  }

  ngOnDestroy(): void {
    // При закритті — повернути фокус елементу, який відкрив модалку.
    this.previousFocus?.focus();
  }

  /** Закриття через кнопку ✕ (Esc обробляє onKeydown). */
  protected close(): void {
    this.closed.emit();
  }

  /** Esc — закриття; Tab/Shift+Tab — фокус-пастка всередині діалогу. */
  @HostListener('document:keydown', ['$event'])
  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape') {
      event.preventDefault();
      this.close();
      return;
    }
    if (event.key !== 'Tab') return;

    const dialogEl = this.dialog().nativeElement;
    const focusable = this.getFocusableElements();
    if (focusable.length === 0) {
      event.preventDefault();
      return;
    }
    const active = this.document.activeElement;
    const inside = active !== null && dialogEl.contains(active);
    const first = focusable[0];
    const last = focusable[focusable.length - 1];
    if (event.shiftKey) {
      // Shift+Tab на першому елементі (або поз межами діалогу) — на останній.
      if (!inside || active === first) {
        event.preventDefault();
        last.focus();
      }
    } else if (!inside || active === last) {
      // Tab на останньому елементі (або поз межами діалогу) — на перший.
      event.preventDefault();
      first.focus();
    }
  }

  /** Усі інтерактивні елементи діалогу (для фокус-пастки). */
  private getFocusableElements(): HTMLElement[] {
    const selector = [
      'a[href]',
      'button:not([disabled])',
      'input:not([disabled])',
      'select:not([disabled])',
      'textarea:not([disabled])',
      '[tabindex]:not([tabindex="-1"])',
    ].join(', ');
    return Array.from(this.dialog().nativeElement.querySelectorAll<HTMLElement>(selector));
  }
}
