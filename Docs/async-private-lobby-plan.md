# План: асинхронный режим частных лобби

Статус: **MVP в работе / реализован базовый контур** (create `playMode`, day deadline, disconnect no-op, mine-list, Unity create UI + My Games).  
Просмотр ходов соперников / журнал шагов — **отменён** (нет action log). Пуши — позже.  
Дата: 2026-12-11.  
Области: Unity-клиент + Laravel API (`yadzee_api`).

## Цель

В частных лобби — опция игры **без таймера хода** и **без проверки онлайна**. Игроки заходят в удобное время (1–3 суток) и делают ход когда хотят (async / correspondence).

## Оценка объёма

| Объём | Оценка |
|---|---|
| MVP: флаг async, без таймера, без online-check, дедлайн 1–3 суток, resume хода | **5–8 дней** |
| + список «мои партии», abandon для 2/3–4, тесты | **+2–3 дня** |
| + пуши «твой ход» (FCM/APNs) | **+4–6 дней** |
| Итого с пушами | **~10–15 дней** |

Без пушей — средний объём. С пушами — крупный (инфраструктуры пушей сейчас нет).

## Что уже есть

- Создание/вход в custom lobby (`maxPlayers` 2–4, пароль, `turnDurationSeconds` 15–180)
- Состояние матча в БД, `currentPlayerId`, score sheet, turns (dice/held/`expires_at`)
- REST: roll / hold / score; live UI через Reverb WS; catch-up `GET /matches/{id}`

## Что мешает сейчас

- Жёсткий turn clock 15–180 с (`MAX_TURN_DURATION_SECONDS`, `game:expire-turns`)
- Stale abandon **1 час**
- Disconnect / reconnect / forfeit пути; `nextSeat` часто только `Online`
- `turn_duration_seconds` — smallint, дни туда не писать
- Нет push (токены / FCM / APNs)

## Фазы

### 1. API-контракт

- Create lobby: `playMode: "realtime" | "async"`, опционально `turnGraceDays: 1|2|3`
- Match DTO: `playMode`, `turnDeadlineAt` (ISO); для async не опираться на reconnect-UI поля
- `GET /api/matches/mine` — активные async-партии + чей ход
- Roll/hold/score/start/resign без изменений контракта; async **не** шлёт disconnect при закрытии приложения

### 2. БД / сервер

- `matches.play_mode` / `is_async` + day-scale дедлайн (отдельное поле или `turns.expires_at`, не `turn_duration_seconds`)
- Индекс для cron по async + `expires_at`
- `GameFlow`: async вне короткого expire-turns; disconnect no-op; `nextSeat` без требования Online
- Просрочка хода: 1v1 — поражение текущего; 3–4 — freeze/skip и продолжить
- `abandonStaleMatches`: realtime 1h; async — по grace days / активности

### 3. Клиент

- Create lobby: переключатель «По очереди / async»; скрыть чипы 30–120 с
- Gameplay: без часов и reconnect-баннеров; чей ход + дедлайн
- «Продолжить партию» из меню через mine-list + существующий restore
- WS опционален; источник правды — REST + resume

### 4. Пуши

- `POST/DELETE /api/device/push-token` + таблица `device_push_tokens`
- FCM HTTP v1 при `YAHTZEE_PUSH_ENABLED=true` + `FCM_PROJECT_ID` / `FCM_CREDENTIALS`
- Job `SendAsyncTurnPush` на старте async и при смене хода
- Клиент: `PushTokenBridge` / `PushNotificationBootstrap` уже в коде

**Сделать вручную:** чеклист — [push-setup.md](push-setup.md) (Firebase SDK, конфиг-файлы, APNs, `.env` FCM, `queue:work`).

## Ключевые файлы

**API:** `LobbyService`, `CreateLobbyRequest`, `LobbyController`, `GameMatch` / match types, `GameFlow`, `YahtzeeRules`, `ExpireTurnsCommand`, `MatchResource`, `GameView`, `PlayerPresence`, `routes/api.php`, `routes/console.php`, realtime/lobby tests

**Client:** `CustomLobbyScreen`, `LobbyListScreen`, `NetworkManager`, `NetworkDtos`, `GameplayScreen`, `MainMenuController`

## Риски

1. **2 vs 3–4:** сейчас 1v1 leave = destroy lobby; для async «оффлайн между ходами» ≠ выход
2. **3–4 leave:** freeze листа — не путать с временным оффлайном
3. **Середина хода:** resume должен поднимать dice/held/`rolls_count`, не только «старт хода»
4. Чётко разделить: просрочен **твой ход** vs простой **всей партии**

## Рекомендация

Сначала MVP: `playMode=async` только в частных лобби, REST-first, day-scale deadline, disconnect игнорируется. Пуши — вторым этапом.
