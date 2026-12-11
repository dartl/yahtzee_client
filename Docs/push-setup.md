# Пуши — что уже сделано и что сделать самому

## Уже в проекте (делать не нужно)

- `PushNotificationBootstrap` — permission, канал уведомлений, автоподхват Firebase Messaging
- `PushTokenBridge` — регистрация токена на `POST /api/device/push-token`
- пакет `com.unity.mobile.notifications`
- сервер: таблица `device_push_tokens`, FCM-отправка, job «Ваш ход» для async
- Настройки → переключатель **«Уведомления „пора ходить“»**: выкл. снимает токен с сервера, вкл. регистрирует снова

---

## Сделать самому (чеклист)

### 1. Firebase-проект

- [ ] Создать проект в [Firebase Console](https://console.firebase.google.com/)
- [ ] Добавить приложение **Android** (package name как в Unity Player Settings)
- [ ] Добавить приложение **iOS** (bundle id как в Unity)
- [ ] Скачать `google-services.json` → положить в `Assets/`
- [ ] Скачать `GoogleService-Info.plist` → положить в `Assets/`
- [ ] Для iOS: в Apple Developer создать APNs key → загрузить в Firebase → Cloud Messaging

### 2. Firebase Unity SDK

- [ ] Скачать [Firebase Unity SDK](https://firebase.google.com/docs/unity/setup)
- [ ] Импортировать в проект минимум:
  - Firebase App
  - Firebase Messaging
  - External Dependency Manager (идёт вместе с SDK)
- [ ] Дождаться Resolve Android dependencies (EDM4U), без ошибок

### 3. Сервер (yadzee_api)

- [ ] `php artisan migrate` (таблица `device_push_tokens`)
- [ ] В Firebase Console → Project settings → Service accounts → Generate new private key → сохранить JSON на сервер
- [ ] В `.env` сервера:

```env
YAHTZEE_PUSH_ENABLED=true
YAHTZEE_PUSH_PROVIDER=fcm
FCM_PROJECT_ID=<id проекта из Firebase>
FCM_CREDENTIALS=/полный/путь/к/service-account.json
```

- [ ] Запустить queue worker: `php artisan queue:work` (или supervisor/systemd на проде)
- [ ] `php artisan config:clear` после правки `.env`

### 4. Сборка и проверка

- [ ] Собрать **device** Android или iOS (в Editor FCM-токен обычно нет)
- [ ] Залогиниться в игре
- [ ] В логах устройства ожидать: `Yahtzee push: Firebase Messaging hooked.`
- [ ] В БД: строка в `device_push_tokens` для вашего user_id
- [ ] В async-матче дождаться хода соперника → пуш «Ваш ход»

---

## Важно

- Без пунктов 1–2 пуши **не** заработают: код клиента ждёт Firebase SDK и конфиг-файлы.
- PC / WebGL пуши не получают — для них остаются «Активная» партии в списке лобби.
- Не коммитьте `google-services.json`, `GoogleService-Info.plist` и service-account JSON в публичный репозиторий, если репозиторий открытый (или держите их в секретах CI).
