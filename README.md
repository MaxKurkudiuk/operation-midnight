# Operation: Midnight

**«Операція: Північ»** — кооперативний 2D Point & Click веб-квест для двох гравців у реальному часі. Двоє гравців сидять за різними комп'ютерами, спілкуються голосом (Discord/Telegram) і разом тікають із засніженої резиденції Санти за 30 хвилин до опівночі.

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core SignalR](https://img.shields.io/badge/ASP.NET_Core-SignalR-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/signalr/introduction)
[![Angular 21](https://img.shields.io/badge/Angular-21-DD0031?logo=angular&logoColor=white)](https://angular.dev/)
[![Tailwind CSS v4](https://img.shields.io/badge/Tailwind_CSS-v4-06B6D4?logo=tailwindcss&logoColor=white)](https://tailwindcss.com/)
[![Web Audio API](https://img.shields.io/badge/Web_Audio-API-F9A03C?logo=webassembly&logoColor=white)](https://developer.mozilla.org/docs/Web/API/Web_Audio_API)
[![Docker Compose](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)](https://docs.docker.com/compose/)

📖 **Документація:** [Action Contract](Docs/ActionContract.md) · [План розробки](Docs/EscapeRoom_Development_Plan.md) · [Етапи](Docs/Stages) · [AGENTS.md](AGENTS.md)

> **Статус:** репозиторій містить повний пакет документації (план, контракт протоколу, покрокові етапи). Код створюється послідовно за етапами `Docs/Stages/Stage-01…Stage-07`.

---

## Про гру

- **Формат:** асиметричний кооператив на 2 гравців (2 комп'ютери, голосовий зв'язок).
- **Тривалість сесії:** 30 хвилин спільного зворотного відліку.
- **Структура:** 3 послідовні кімнати; кожен гравець бачить власну частину локації та свої загадки.
- **Мета:** пройти всі три кімнати й одночасно натиснути «ПУСК» санчат до того, як куранти проб'ють північ.

| Кімната | Гравець 1 (`Player1`) | Гравець 2 (`Player2`) |
| :--- | :--- | :--- |
| **1. Вітальня** | Ялинка з гірляндою, камін із шухлядою, настінний годинник | Комора ельфів: дошка з дитячими малюнками, старе радіо |
| **2. Майстерня** | Пульт конвеєра подарунків, пневмопошта, двері гаража з кодом | Архів листів дітей, приймач пневмопошти |
| **3. Диспетчерська** | Панель приладів санчат, навігатор, кнопка «ПУСК» | Генератор із 4 тумблерами, метеорадар, кнопка «ПУСК» |

Гравці бачать лише свою половину інформації: хтось читає підказку вголос, інший вводить її у своєму інтерфейсі. Усі перевірки відбуваються на сервері.

---

## Технології

| Шар | Стек |
| :--- | :--- |
| **Backend** | .NET 10 Web API, ASP.NET Core SignalR, In-Memory стан (`ConcurrentDictionary`, без БД) |
| **Frontend** | Angular 21 (standalone, signals, `OnPush`, zoneless), Tailwind CSS v4 |
| **Real-time** | Один SignalR-хаб `/hubs/game`, сервер — єдине джерело істини (Server-Authoritative) |
| **Сцена** | HTML + Tailwind, контейнер 16:9, клікабельні зони у відсотках; без ігрових рушіїв |
| **Звук** | Web Audio API (без аудіофайлів і зовнішніх бібліотек) |
| **Деплой** | Docker Compose: .NET API + Nginx (роздача Angular і проксування `/hubs/`) |

---

## Документація

| Документ | Призначення |
| :--- | :--- |
| [`Docs/ActionContract.md`](Docs/ActionContract.md) | **Єдине джерело істини** протоколу: методи хабу, події, DTO, дії, payload, тексти фідбеку, константи |
| [`Docs/EscapeRoom_Development_Plan.md`](Docs/EscapeRoom_Development_Plan.md) | Концепція, архітектура, структура проєкту, план реалізації |
| [`Docs/Stages/`](Docs/Stages) | Покрокові інструкції для кожного з 7 етапів розробки |
| [`AGENTS.md`](AGENTS.md) | Конвенції коду та правила для розробників і AI-агентів |

---

## Структура проєкту

```text
.
├── AGENTS.md
├── README.md
├── docker-compose.yml
├── scripts/                       # Скрипти запуску (тунель для гри через інтернет)
├── Docs/                          # План, контракт, етапи
├── backend/
│   ├── OperationMidnight.Api/     # .NET 10 Web API + SignalR
│   └── OperationMidnight.Api.Tests/  # xUnit-тести
└── frontend/
    └── escape-room-ui/            # Angular 21 + Tailwind CSS v4
```

Детальне дерево файлів — у [`Docs/EscapeRoom_Development_Plan.md`](Docs/EscapeRoom_Development_Plan.md), розділ 3.

---

## Швидкий старт (розробка)

### Вимоги

- [.NET SDK 10](https://dotnet.microsoft.com/)
- [Node.js 22+](https://nodejs.org/) із npm (Angular CLI можна запускати через `npx`, глобально ставити не обов'язково)
- Docker + Docker Compose — лише для запуску в контейнерах

### 1. Backend

```bash
dotnet run --project backend/OperationMidnight.Api
```

API слухає `http://localhost:5000`, хаб доступний за адресою `http://localhost:5000/hubs/game`.

### 2. Frontend

```bash
cd frontend/escape-room-ui
npm install
npx ng serve
```

Застосунок відкривається на `http://localhost:4200`. Запити до `/hubs/*` проксуються на `http://localhost:5000` через `proxy.conf.json` (WebSocket увімкнено), тому жодних URL бекенду в коді клієнта немає.

### 3. Як пограти вдвох локально

1. Відкрий `http://localhost:4200` у звичайному вікні, введи ім'я та створи кімнату.
2. Скопіюй 4-літерний код кімнати (або посилання з `?room=КОД`).
3. Відкрий те саме посилання в іншому браузері чи вікні інкогніто, введи інше ім'я та приєднайся за кодом.
4. Обидва гравці переходять на ігровий екран; таймер стартує в момент приєднання другого гравця. Перезавантаження сторінки повертає в кімнату (токен зберігається в `sessionStorage`).

### 4. Гра через інтернет (MS Dev Tunnels)

Бекенд уміє сам роздавати зібраний фронтенд (`Frontend:DistPath` в appsettings), тож уся гра хоститься на **одному порті** — зручно виносити її у мережу через тунель. Скрипт `scripts/run-tunnel.ps1` робить усе одним кроком:

```powershell
# один раз: установити CLI та увійти (відкриється браузер, MS/GitHub-акаунт)
winget install Microsoft.devtunnel
devtunnel user login

# далі — одним кроком:
pwsh -File scripts/run-tunnel.ps1
```

Скрипт за потреби збирає фронтенд (`npx ng build`; примусово — ключ `-RebuildFrontend`), піднімає бекенд на `http://localhost:5000` та хостить **постійний** тунель `operation-midnight` з anonymous-доступом. У консолі з'являється URL виду `https://<...>.devtunnels.ms` — **друзі відкривають його у звичайному браузері**, нічого встановлювати чи створювати акаунти не треба. Один гравець створює кімнату, другий приєднується за 4-літерним кодом. URL тунеля постійний — можна одразу зберегти в закладки. `Ctrl+C` зупиняє тунель і бекенд.

Нюанси:

- Скрипт працює в **Development**-оточенні → dev-методи хабу (`DevSetRoom`, `DevSetRemaining`) доступні й через тунель (вимагають код кімнати + playerToken). Для «бойового» режиму запускай бекенд у Production-оточенні.
- Якщо порт 5000 зайнятий старою інстанцією бекенду, скрипт попередить і попросить її зупинити.
- MS Dev Tunnels — public preview **без SLA**: якщо тунель одного дня перестане працювати, видали його (`devtunnel delete operation-midnight`) і запусти скрипт заново — URL відновиться.
- SignalR автоматично впаде на long-polling, якщо websocket-з'єднання через тунель не встановиться — гравці навіть цього не помітять, ігровий процес не ламається.

---

## Конфігурація

`backend/OperationMidnight.Api/appsettings.json`:

```json
{
  "Game": {
    "RoundMinutes": 30,
    "LaunchWindowSeconds": 3,
    "RoomTtlHours": 2
  },
  "Cors": {
    "AllowedOrigins": [ "http://localhost:4200" ]
  },
  "Frontend": {
    "DistPath": "../../frontend/escape-room-ui/dist/escape-room-ui/browser"
  }
}
```

| Ключ | Призначення | Типово |
| :--- | :--- | :--- |
| `Game:RoundMinutes` | Тривалість раунду, хв | `30` |
| `Game:LaunchWindowSeconds` | Вікно одночасного натискання «ПУСК» двома гравцями, с | `3` |
| `Game:RoomTtlHours` | Час життя неактивної кімнати в пам'яті, год | `2` |
| `Cors:AllowedOrigins` | Дозволені origin-и (у dev не потрібні завдяки проксі) | `http://localhost:4200` |
| `Frontend:DistPath` | Шлях до зібраного фронтенду, який бекенд роздає сам (якщо папки немає — блок пропускається; у Docker фронтенд роздає Nginx) | `../../frontend/escape-room-ui/dist/escape-room-ui/browser` |

У Development доступні інструменти для ручного тестування (поза `Development` повертають «Невідома дія.»):
- методи хабу `DevSetRoom(roomCode, playerToken, roomIndex)` і `DevSetRemaining(roomCode, playerToken, seconds)` — перехід одразу до потрібної кімнати / скорочення таймера;
- параметр `?debug=true` у грі — показує межі, `id` і координати хотспотів.

---

## Перевірка та тести

```bash
# Збірка бекенду
dotnet build backend/OperationMidnight.Api

# Тести бекенду (xUnit)
dotnet test backend/OperationMidnight.Api.Tests

# Збірка фронтенду
cd frontend/escape-room-ui && npx ng build
```

---

## Запуск у Docker

```bash
docker compose up --build
```

- `api` — .NET API на внутрішньому порту `8080`;
- `web` — Nginx із зібраним Angular і проксуванням `/hubs/` на `api:8080`, доступний на `http://localhost:8080`.

Для гри з двох різних пристроїв у локальній мережі відкривай `http://<IP-хоста>:8080`. Для гри через інтернет потрібен HTTPS/WSS (сертифікат у Nginx або HTTPS-тунель на зразок Cloudflare Tunnel / ngrok).

---

## Як це працює (для розробників)

- **Server-Authoritative:** клієнт відправляє `PerformAction(roomCode, playerToken, actionType, payload)` і отримує `ActionFeedbackDto`; сервер валідує роль, передумови й значення, змінює стан кімнати та розсилає всім `StateUpdated(RoomStateDto)`.
- **Гейти:** прогрес неможливо обійти самотужки — сервер вимагає виконання кроків партнера (годинник ← радіо, двері гаража ← відкрита капсула, координати ← баланс генератора, «ПУСК» ← баланс + координати).
- **Потокобезпека:** зміна стану й snapshot DTO — під `lock (room.SyncLock)`, розсилка — після виходу з lock.
- **Таймер:** сервер лише фіксує `StartedAtUtc`/`EndsAtUtc`/`FinishedAtUtc` і переводить гру в `Lost`/`Won`; локальний відлік на клієнті йде від `remainingSeconds`, витрачений час після фінішу — із `elapsedSeconds`.
- **Перепідключення:** автоперепідключення з бекофом; після відновлення з'єднання клієнт повторно викликає `Reconnect`, щоб повернутися в SignalR-групу кімнати.

Усі деталі — у [`Docs/ActionContract.md`](Docs/ActionContract.md).
