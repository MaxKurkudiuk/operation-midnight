# Етап 7: Візуальні асети, звуковий супровід та Docker-деплой

## Мета етапу
Замінити тимчасові заглушки кімнат на повноцінні 2D-ілюстрації (рівно 16:9), відкалібрувати координати хотспотів під реальні об'єкти, додати звукові ефекти без зовнішніх бібліотек (Web Audio API, керування полем `feedback.sound`) і налаштувати запуск усього проєкту через Docker Compose.

## Кроки реалізації

### Крок 7.1: Підготовка 6 фонових ілюстрацій (`frontend/escape-room-ui/public/assets/rooms/`)
Згенеруй 6 зображень у **точному співвідношенні 16:9** (напр., 1920×1080 або 1536×864; після генерації перевір розміри й за потреби обріж/масштабуй), збережи як `.webp`:
`room1-p1.webp`, `room1-p2.webp`, `room2-p1.webp`, `room2-p2.webp`, `room3-p1.webp`, `room3-p2.webp`.

Єдиний стильовий суфікс промпту:
> **Єдиний стиль:** `cozy 2D vector game background illustration, warm Christmas lighting, clean outlines, point and click escape room art style, 16:9 aspect ratio, no text`

- **`room1-p1.webp`:** Cozy Santa living room with a decorated Christmas tree with colorful lights on the left, a warm brick fireplace with a wooden drawer in the center, and an antique wall clock above it.
- **`room1-p2.webp`:** Cozy elf storage room with a corkboard holding a child's colorful drawing of a Christmas tree on the left, and a wooden desk with a vintage dial radio on the right.
- **`room2-p1.webp`:** Santa's toy workshop with a conveyor belt carrying wrapped gift boxes, a wrapping control console in the center, a brass pneumatic tube on the right, and a locked metal door with a keypad.
- **`room2-p2.webp`:** Elf mail archive room with tall wooden shelves full of letters and a big open catalog book on a desk on the left, and a brass pneumatic tube receiver basket on the right.
- **`room3-p1.webp`:** Inside the cockpit of a high-tech magic Santa sleigh, glowing dashboard with temperature and voltage gauges, navigation screen, and a big red launch button.
- **`room3-p2.webp`:** North Pole weather control station with a heavy electrical generator panel with 4 toggle switches on the left, a glowing green weather radar screen in the center, and a red launch button on the right.

Вимоги до фонів:
- жодних написів/цифр на картинці (коди, `104.5`, `2027`, `NP-90-24` малюються HTML-ом у модалках);
- об'єкти, до яких прив'язані хотспоти (`rooms.config.ts`), добре розрізнювані й не перекриваються модалками;
- файли однакового розміру, щоб `%`-координати були переносимими.

### Крок 7.2: Калібрування координат хотспотів
1. Режим `?debug=true` уже реалізовано в `RoomStageComponent` (Етап 3): червоні рамки + `id` і `x/y/width/height` у `%`.
2. Відкрий кожну з 6 сцен із `?debug=true`, піджени `x`, `y`, `width`, `height` у `rooms.config.ts`, щоб зона точно збігалася з намальованим предметом.
3. Перевір, що `hotspots` рендеряться поверх фону (`z-index`), не перетинаються між собою та мають мінімальну площу ~4–5% сцени для зручного кліку.

### Крок 7.3: Звуковий сервіс (`src/app/core/services/sound.service.ts`)
`SoundService` (`providedIn: 'root'`) на вбудованому `AudioContext` (без `.mp3` і зовнішніх бібліотек):
- `muted = signal<boolean>(...)` — початкове значення з `localStorage` (`om.muted`), `toggleMute()` зберігає новий стан у `localStorage`.
- `AudioContext` створюється ліниво; `resume()` викликається на **першому жесті користувача** (глобальний обробник `pointerdown`/`keydown` один раз, потім знімається) — інакше браузерна політика autoplay заблокує звук.
- Методи: `playClick()` (короткий м'який клік), `playSuccess()` (двотоновий дзвіночок), `playError()` (низький глухий сигнал), `playLaunch()` (короткий «пусковий» тон), `playVictory()` (святковий акорд). Усі — синтез через `OscillatorNode`/`GainNode` з плавною огинаючою; якщо `muted()` — тихо виходять.
- `playForFeedback(feedback: ActionFeedbackDto | null)`: `sound: "click" | "success" | "error" | "launch" | "victory"` → відповідний метод; `sound: null` → **нічого не грати**. Жодних інших правил вибору звуку за `success` немає.
- Прив'язка: `effect()` у `AppComponent` (або `GameContainerComponent`) на `gameHub.lastFeedback()` → `playForFeedback`; перехід `status` у `Won` → `playVictory()`; кліки по хотспотах/кнопках → `playClick()`.
- Кнопка Mute у `HudBarComponent` (іконка 🔊/🔇, `aria-label`, `aria-pressed`).

### Крок 7.4: Контейнеризація (`Dockerfile`, `nginx.conf`, `docker-compose.yml`)
1. **`backend/OperationMidnight.Api/Dockerfile`** (multi-stage):
   - build: `FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build`, `WORKDIR /src`, копіювання `.csproj`, `dotnet restore`, копіювання решти, `dotnet publish -c Release -o /app/publish --no-restore`;
   - runtime: `FROM mcr.microsoft.com/dotnet/aspnet:10.0`, `WORKDIR /app`, копіювання `/app/publish`, `ENV ASPNETCORE_HTTP_PORTS=8080`, `EXPOSE 8080`, `ENTRYPOINT ["dotnet", "OperationMidnight.Api.dll"]`.
   - `backend/.dockerignore`: `bin/`, `obj/`, `**/bin/`, `**/obj/`, тестові проєкти.
2. **`frontend/escape-room-ui/Dockerfile`** (multi-stage):
   - build: `FROM node:22-alpine AS build`, `WORKDIR /app`, `npm ci`, копіювання коду, `npx ng build --configuration production` (output — `dist/escape-room-ui/browser`);
   - runtime: `FROM nginx:alpine`, копіювання зібраного у `/usr/share/nginx/html`, конфіг `nginx.conf` у `/etc/nginx/conf.d/default.conf`, `EXPOSE 80`.
   - `.dockerignore`: `node_modules/`, `dist/`, `.angular/`.
3. **`frontend/escape-room-ui/nginx.conf`** — SPA fallback + проксування SignalR (зверни увагу: `$` не екранується, WebSocket та таймаути обов'язкові):
   ```nginx
   server {
       listen 80;
       server_name _;
       root /usr/share/nginx/html;
       index index.html;

       location /hubs/ {
           proxy_pass http://api:8080;
           proxy_http_version 1.1;
           proxy_set_header Upgrade $http_upgrade;
           proxy_set_header Connection "upgrade";
           proxy_set_header Host $host;
           proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
           proxy_set_header X-Forwarded-Proto $scheme;
           proxy_buffering off;
           proxy_read_timeout 3600s;
       }

       location / {
           try_files $uri $uri/ /index.html;
       }
   }
   ```
   Фронтенд використовує відносний `/hubs/game`, тому окремих змінних середовища для URL API не потрібно.
4. **`docker-compose.yml`** у корені репозиторію:
   ```yaml
   services:
     api:
       build:
         context: ./backend/OperationMidnight.Api
       expose:
         - "8080"
       environment:
         - ASPNETCORE_ENVIRONMENT=Production
     web:
       build:
         context: ./frontend/escape-room-ui
       ports:
         - "8080:80"
       depends_on:
         - api
   ```
5. **Для гри через інтернет:** потрібен HTTPS/WSS (сертифікат у Nginx або тунель на кшталт Cloudflare Tunnel / ngrok на порт 80 → публічний HTTPS). Для локальної мережі достатньо `http://<IP-хоста>:8080`. У Production `Cors:AllowedOrigins` не потрібен (same-origin через Nginx), але якщо задається — має містити фактичний origin.

## Критерій перевірки
1. `docker compose up --build` піднімає `api` і `web`; `http://localhost:8080` відкриває лобі, SignalR-з'єднання встановлюється через проксі Nginx (`/hubs/game` → WebSocket).
2. Відкрити `http://<IP-хоста>:8080` з двох різних пристроїв у локальній мережі (або через HTTPS-тунель) і повністю пройти новорічний квест зі звуком та ілюстраціями.
3. Хотспоти на всіх 6 сценах точно збігаються з намальованими об'єктами (перевірено з `?debug=true`); звук вмикається після першого кліку, Mute переживає перезавантаження сторінки.
