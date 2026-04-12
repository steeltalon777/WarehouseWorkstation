# Device Token 403 Error - Информация для серверной команды

## Проблема
При проверке device token через `POST /api/v1/ping` получаем **403 Forbidden**.

## Что отправляет клиент (WarehouseAIWorkstation)

### Заголовки:
```
X-Device-Token: 6aa72830-f583-4e17-9063-3806f1ed3cc5
```

### Payload:
```json
{
  "site_id": 0,
  "device_id": 0,
  "last_server_seq": 0,
  "outbox_count": 0,
  "client_time": "2026-04-12T..."
}
```

**Важно:** `device_id: 0` — это заглушка, т.к. клиент ещё не знает свой device_id до bootstrap.

## Анализ проблемы

Согласно DeepSeek анализу, функция `require_device_auth` в `app/api/deps.py`:

1. **Сейчас:** Ищет устройство через `get_by_id(device_id)` → получает None для device_id=0 → 403
2. **Нужно:** Искать устройство через `get_by_device_token(device_token)` → найти по X-Device-Token заголовку

## Запрос к серверной команде

### 1. Проверить существование устройства в БД:
```sql
SELECT id, device_code, device_token, is_active 
FROM devices 
WHERE device_token = '6aa72830-f583-4e17-9063-3806f1ed3cc5';
```

### 2. Исправить `require_device_auth` (предложение от DeepSeek):

```python
async def require_device_auth(
    *,
    request: Request,
    uow: UnitOfWork,
    site_id: UUID | int | str,
    device_id: UUID | int | str,
    device_token: str | None,
    client_version: str | None,
) -> Device:
    """Аутентификация устройства по токену."""
    if not device_token:
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="missing device token",
        )

    # 1. Парсим токен
    try:
        token_uuid = UUID(device_token)
    except ValueError:
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="invalid device token format",
        )

    # 2. Ищем по токену, а не по ID
    device = await uow.devices.get_by_device_token(token_uuid)
    if device is None:
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="device not found",
        )

    if not device.is_active:
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="device is inactive",
        )

    # 3. Опционально: проверяем соответствие device_id если он передан (не 0)
    if device_id and str(device_id) != "0" and str(device.id) != str(device_id):
        raise HTTPException(
            status_code=status.HTTP_403_FORBIDDEN,
            detail="device token does not match device id",
        )

    await uow.devices.update_last_seen(
        device_id=device.id,
        ip=get_client_ip(request),
        client_version=client_version,
    )
    return device
```

### 3. Альтернативное временное решение:
Для `/api/v1/ping` использовать отдельную функцию без `require_device_auth`, которая:
- Читает `X-Device-Token` заголовок
- Ищет устройство через `get_by_device_token`
- Возвращает OK если устройство найдено и активно

## Контекст
- **Клиент:** WarehouseAIWorkstation (.NET 8 WPF)
- **Device Token:** `6aa72830-f583-4e17-9063-3806f1ed3cc5`
- **Root Token:** `9d5c0496-a32b-4d55-be0d-1fcfede4fd5a`
- **SyncServer URL:** `http://127.0.0.1:8000`
- **Endpoint:** `POST /api/v1/ping`

## Лог ошибки (клиентская сторона)
```
Device token validation failed. 
StatusCode=403
ErrorPreview="forbidden" (или детализация от сервера)
```

## Контакты
После исправления на сервере, протестируем с теми же credentials.
