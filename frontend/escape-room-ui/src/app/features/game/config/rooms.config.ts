import { RoomSceneConfig, SceneRole } from '../../../core/models/hotspot.models';

/**
 * Конфігурація сцен для кожної пари (roomIndex, role) — крок 3.1 Етапу 3.
 * Джерело переліку зон — Docs/Stages/Stage-03-Scene-Engine.md §3.1.
 *
 * Координати хотспотів — ОРІЄНТОВНІ (0..100, без перекриттів): калібруватимуться
 * режимом ?debug=true (частина C) і уточнюватимуться на Етапах 4–7 разом з
 * ілюстраціями (зараз — тимчасові SVG-заглушки рівно 16:9 у public/assets/rooms).
 */

/** Індекс кімнати (як RoomStateDto.currentRoomIndex). */
export type RoomIndex = 1 | 2 | 3;

/** Таблиця всіх сцен: кімната × роль. */
export type SceneTable = Record<RoomIndex, Record<SceneRole, RoomSceneConfig>>;

/** Сцени всіх кімнат. Ключі ідентифікаторів зон — room{N}-p{1|2}-{зона}. */
export const ROOM_SCENES: SceneTable = {
  // ─── Кімната 1: Вітальня / Комора ельфів ──────────────────────────────────
  1: {
    Player1: {
      background: 'assets/rooms/room1-p1.jpg',
      title: 'Кімната 1: Вітальня біля каміна',
      hotspots: [
        {
          id: 'room1-p1-garland',
          label: 'Ялинка з гірляндою',
          x: 6,
          y: 24,
          width: 26,
          height: 60,
          modalType: 'garland',
        },
        {
          id: 'room1-p1-drawer',
          label: 'Шухляда каміна',
          x: 44,
          y: 66,
          width: 16,
          height: 14,
          modalType: 'drawer',
        },
        {
          id: 'room1-p1-clock',
          label: 'Настінний годинник',
          x: 72,
          y: 14,
          width: 16,
          height: 20,
          modalType: 'clock',
        },
      ],
    },
    Player2: {
      background: 'assets/rooms/room1-p2.jpg',
      title: 'Кімната 1: Комора ельфів',
      hotspots: [
        {
          id: 'room1-p2-elf-board',
          label: 'Дошка з малюнком',
          x: 12,
          y: 16,
          width: 30,
          height: 38,
          modalType: 'elf-board',
        },
        {
          id: 'room1-p2-radio',
          label: 'Ретро-радіо',
          x: 60,
          y: 48,
          width: 22,
          height: 18,
          modalType: 'radio',
        },
      ],
    },
  },

  // ─── Кімната 2: Пакувальний пульт / Архів листів ──────────────────────────
  2: {
    Player1: {
      background: 'assets/rooms/room2-p1.jpg',
      title: 'Кімната 2: Пакувальний пульт',
      hotspots: [
        {
          id: 'room2-p1-conveyor',
          label: 'Пульт конвеєра',
          x: 8,
          y: 30,
          width: 34,
          height: 44,
          modalType: 'conveyor',
        },
        {
          id: 'room2-p1-pneumatic-send',
          label: 'Труба пневмопошти',
          x: 50,
          y: 18,
          width: 20,
          height: 58,
          modalType: 'pneumatic-send',
        },
        {
          id: 'room2-p1-garage-door',
          label: 'Кодовий замок',
          x: 78,
          y: 36,
          width: 16,
          height: 28,
          modalType: 'garage-door',
        },
      ],
    },
    Player2: {
      background: 'assets/rooms/room2-p2.jpg',
      title: 'Кімната 2: Архів листів',
      hotspots: [
        {
          id: 'room2-p2-letter-archive',
          label: 'Каталог листів',
          x: 10,
          y: 14,
          width: 36,
          height: 60,
          modalType: 'letter-archive',
        },
        {
          id: 'room2-p2-pneumatic-receive',
          label: 'Приймач пневмопошти',
          x: 62,
          y: 30,
          width: 22,
          height: 36,
          modalType: 'pneumatic-receive',
        },
      ],
    },
  },

  // ─── Кімната 3: Кабіна санчат / Метеостанція ──────────────────────────────
  3: {
    Player1: {
      background: 'assets/rooms/room3-p1.jpg',
      title: 'Кімната 3: Кабіна санчат',
      hotspots: [
        {
          id: 'room3-p1-sleigh-dashboard',
          label: 'Панель приладів і навігатор',
          x: 10,
          y: 34,
          width: 44,
          height: 36,
          modalType: 'sleigh-dashboard',
        },
        {
          id: 'room3-p1-launch',
          label: 'Кнопка ПУСК',
          x: 64,
          y: 56,
          width: 18,
          height: 18,
          modalType: 'launch',
        },
      ],
    },
    Player2: {
      background: 'assets/rooms/room3-p2.jpg',
      title: 'Кімната 3: Метеостанція',
      hotspots: [
        {
          id: 'room3-p2-power-generator',
          label: 'Щиток генератора',
          x: 8,
          y: 26,
          width: 32,
          height: 48,
          modalType: 'generator',
        },
        {
          id: 'room3-p2-weather-radar',
          label: 'Радар',
          x: 56,
          y: 12,
          width: 30,
          height: 34,
          modalType: 'weather-radar',
        },
        {
          id: 'room3-p2-launch',
          label: 'Кнопка ПУСК',
          x: 60,
          y: 58,
          width: 20,
          height: 20,
          modalType: 'launch',
        },
      ],
    },
  },
};

/** Зручний доступ до сцени конкретної кімнати й ролі. */
export function getScene(roomIndex: RoomIndex, role: SceneRole): RoomSceneConfig {
  return ROOM_SCENES[roomIndex][role];
}
