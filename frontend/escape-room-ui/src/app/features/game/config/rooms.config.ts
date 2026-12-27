import { RoomSceneConfig, SceneRole } from '../../../core/models/hotspot.models';

/**
 * Конфігурація сцен для кожної пари (roomIndex, role) — крок 3.1 Етапу 3.
 * Джерело переліку зон — Docs/Stages/Stage-03-Scene-Engine.md §3.1.
 *
 * Координати хотспотів — відкалібровані під ілюстрації Етапу 7 (0..100, без
 * перекриттів); фонові ілюстрації — .jpg рівно 16:9 у public/assets/rooms.
 * Фінальна доводка — людиною через ?debug=true (частина B робочого плану).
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
          x: 5,
          y: 10,
          width: 30,
          height: 70,
          modalType: 'garland',
        },
        {
          id: 'room1-p1-drawer',
          label: 'Шухляда каміна',
          x: 40,
          y: 46,
          width: 20,
          height: 20,
          modalType: 'drawer',
        },
        {
          id: 'room1-p1-clock',
          label: 'Настінний годинник',
          x: 44,
          y: 9,
          width: 13,
          height: 32,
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
          x: 5,
          y: 13,
          width: 25,
          height: 43,
          modalType: 'elf-board',
        },
        {
          id: 'room1-p2-radio',
          label: 'Ретро-радіо',
          x: 76,
          y: 47,
          width: 20,
          height: 20,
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
          x: 2,
          y: 40,
          width: 32,
          height: 55,
          modalType: 'conveyor',
        },
        {
          id: 'room2-p1-pneumatic-send',
          label: 'Труба пневмопошти',
          x: 70,
          y: 8,
          width: 12,
          height: 72,
          modalType: 'pneumatic-send',
        },
        {
          id: 'room2-p1-garage-door',
          label: 'Кодовий замок',
          x: 83,
          y: 31,
          width: 15,
          height: 59,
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
          x: 0,
          y: 0,
          width: 40,
          height: 80,
          modalType: 'letter-archive',
        },
        {
          id: 'room2-p2-pneumatic-receive',
          label: 'Приймач пневмопошти',
          x: 72,
          y: 42,
          width: 16,
          height: 50,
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
          x: 20,
          y: 48,
          width: 58,
          height: 13,
          modalType: 'sleigh-dashboard',
        },
        {
          id: 'room3-p1-launch',
          label: 'Кнопка ПУСК',
          x: 62,
          y: 61,
          width: 14,
          height: 29,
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
          x: 5,
          y: 25,
          width: 20,
          height: 45,
          modalType: 'generator',
        },
        {
          id: 'room3-p2-weather-radar',
          label: 'Радар',
          x: 38,
          y: 35,
          width: 24,
          height: 27,
          modalType: 'weather-radar',
        },
        {
          id: 'room3-p2-launch',
          label: 'Кнопка ПУСК',
          x: 65,
          y: 58,
          width: 15,
          height: 28,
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
