# 🎰 BTC Lottery API — Setup & Usage Guide

---

## 🇬🇧 English

### Prerequisites

- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0)
- PostgreSQL (or SQL Server)
- Bitcoin node with RPC enabled (e.g. Flux)

### 1. Configure the application

Edit `appsettings.json` (or use environment variables / user-secrets in production):

```jsonc
{
  "ConnectionStrings": {
    "LotteryDb": "Host=localhost;Database=lottery;Username=postgres;Password=YOUR_PASSWORD"
  },
  "BitcoinRpc": {
    "Host": "127.0.0.1",       // Bitcoin node IP
    "Port": 8332,               // RPC port
    "Username": "rpcuser",      // RPC username
    "Password": "rpcpassword",  // RPC password
    "MinConfirmations": 3       // Required confirmations for payment
  },
  "Lottery": {
    "TicketPriceBtc": 0.001,
    "MaxTicketsPerWallet": 5,
    "OwnerWalletAddress": "bc1q_OWNER_ADDRESS",
    "DepositWalletAddress": "bc1q_DEPOSIT_ADDRESS",
    "AdminApiKey": "GENERATE_A_STRONG_KEY_HERE",
    "OwnerCutPercent": 0.05,
    "MainWinnerPercent": 0.70,
    "AdditionalWinnersPercent": 0.25,
    "AdditionalWinnerThreshold": 500,
    "PayoutMaxRetries": 3
  }
}
```

> ⚠️ **Never commit real credentials.** Use `dotnet user-secrets` or environment variables:
> ```bash
> export BitcoinRpc__Username=rpcuser
> export BitcoinRpc__Password=rpcpassword
> export Lottery__AdminApiKey=my-secret-key
> ```

### 2. Create the database

```bash
cd JanIvanProject.Api
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 3. Run the API

```bash
dotnet run --project JanIvanProject.Api
```

The API starts at `https://localhost:7201`. Open `https://localhost:7201/swagger` for interactive docs.

### 4. API Endpoints

| Method | Endpoint                          | Auth         | Description                          |
|--------|-----------------------------------|--------------|--------------------------------------|
| POST   | `/api/buy-ticket`                 | —            | Buy tickets with a verified BTC tx   |
| GET    | `/api/user-status?walletAddress=` | —            | Check ticket count & remaining quota |
| GET    | `/api/pot`                        | —            | Current pot value & next draw date   |
| GET    | `/api/history`                    | —            | Past draw results & winners          |
| POST   | `/api/draw`                       | `X-Api-Key`  | Admin-only: trigger draw manually    |

### 5. Usage examples

**Buy a ticket:**
```bash
curl -X POST https://localhost:7201/api/buy-ticket \
  -H "Content-Type: application/json" \
  -d '{
    "walletAddress": "bc1qYOUR_WALLET",
    "transactionId": "TX_HASH_HERE",
    "count": 1
  }'
```

**Check user status:**
```bash
curl "https://localhost:7201/api/user-status?walletAddress=bc1qYOUR_WALLET"
```

**Check pot:**
```bash
curl https://localhost:7201/api/pot
```

**View history:**
```bash
curl https://localhost:7201/api/history
```

**Trigger draw (admin):**
```bash
curl -X POST https://localhost:7201/api/draw \
  -H "X-Api-Key: YOUR_ADMIN_KEY"
```

### 6. Automatic draw

The `DrawSchedulerService` runs automatically. On the **last day of each month at 23:55 UTC**, it:
1. Collects all verified, un-drawn tickets
2. Selects winners using cryptographically secure RNG
3. Sends BTC payouts via RPC (with retry on failure)

### 7. Winner selection rules

| Condition         | Main winner | Additional winners          | Owner |
|-------------------|-------------|-----------------------------|-------|
| < 500 tickets     | 95%         | —                           | 5%    |
| ≥ 500 tickets     | 70%         | 1 per 500 tickets share 25% | 5%    |

---

## 🇷🇺 Русский

### Требования

- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0)
- PostgreSQL (или SQL Server)
- Bitcoin-нода с включённым RPC (например, Flux)

### 1. Настройка

Отредактируйте `appsettings.json` (или используйте переменные окружения в продакшене):

```jsonc
{
  "ConnectionStrings": {
    "LotteryDb": "Host=localhost;Database=lottery;Username=postgres;Password=ВАШ_ПАРОЛЬ"
  },
  "BitcoinRpc": {
    "Host": "127.0.0.1",       // IP Bitcoin-ноды
    "Port": 8332,               // RPC-порт
    "Username": "rpcuser",      // RPC-логин
    "Password": "rpcpassword",  // RPC-пароль
    "MinConfirmations": 3       // Минимум подтверждений для оплаты
  },
  "Lottery": {
    "TicketPriceBtc": 0.001,
    "MaxTicketsPerWallet": 5,
    "OwnerWalletAddress": "bc1q_АДРЕС_ВЛАДЕЛЬЦА",
    "DepositWalletAddress": "bc1q_АДРЕС_ДЕПОЗИТА",
    "AdminApiKey": "СГЕНЕРИРУЙТЕ_НАДЁЖНЫЙ_КЛЮЧ",
    "OwnerCutPercent": 0.05,
    "MainWinnerPercent": 0.70,
    "AdditionalWinnersPercent": 0.25,
    "AdditionalWinnerThreshold": 500,
    "PayoutMaxRetries": 3
  }
}
```

> ⚠️ **Никогда не коммитьте реальные пароли.** Используйте `dotnet user-secrets` или переменные окружения:
> ```bash
> export BitcoinRpc__Username=rpcuser
> export BitcoinRpc__Password=rpcpassword
> export Lottery__AdminApiKey=мой-секретный-ключ
> ```

### 2. Создание базы данных

```bash
cd JanIvanProject.Api
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 3. Запуск API

```bash
dotnet run --project JanIvanProject.Api
```

API запустится на `https://localhost:7201`. Swagger-документация: `https://localhost:7201/swagger`.

### 4. Эндпоинты API

| Метод  | Эндпоинт                          | Авторизация  | Описание                                  |
|--------|------------------------------------|--------------|-------------------------------------------|
| POST   | `/api/buy-ticket`                  | —            | Купить билеты (подтверждённая BTC-транз.)  |
| GET    | `/api/user-status?walletAddress=`  | —            | Статус: кол-во билетов, остаток            |
| GET    | `/api/pot`                         | —            | Текущий банк и дата следующего розыгрыша   |
| GET    | `/api/history`                     | —            | История розыгрышей и победители            |
| POST   | `/api/draw`                        | `X-Api-Key`  | Ручной розыгрыш (только для админа)        |

### 5. Примеры использования

**Купить билет:**
```bash
curl -X POST https://localhost:7201/api/buy-ticket \
  -H "Content-Type: application/json" \
  -d '{
    "walletAddress": "bc1qВАШ_КОШЕЛЁК",
    "transactionId": "ХЕШ_ТРАНЗАКЦИИ",
    "count": 1
  }'
```

**Проверить статус:**
```bash
curl "https://localhost:7201/api/user-status?walletAddress=bc1qВАШ_КОШЕЛЁК"
```

**Проверить банк:**
```bash
curl https://localhost:7201/api/pot
```

**Запустить розыгрыш (админ):**
```bash
curl -X POST https://localhost:7201/api/draw \
  -H "X-Api-Key: ВАШ_КЛЮЧ_АДМИНА"
```

### 6. Автоматический розыгрыш

`DrawSchedulerService` работает автоматически. В **последний день каждого месяца в 23:55 UTC** он:
1. Собирает все подтверждённые нерозыгранные билеты
2. Выбирает победителей криптографически безопасным генератором случайных чисел
3. Отправляет BTC-выплаты через RPC (с повторными попытками при ошибке)

### 7. Правила выбора победителей

| Условие           | Главный приз | Дополнительные победители       | Владелец |
|--------------------|-------------|----------------------------------|----------|
| < 500 билетов      | 95%         | —                                | 5%       |
| ≥ 500 билетов      | 70%         | 1 на каждые 500, делят 25% поровну | 5%       |

---

## 🇪🇸 Español

### Requisitos

- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0)
- PostgreSQL (o SQL Server)
- Nodo Bitcoin con RPC habilitado (ej. Flux)

### 1. Configuración

Edite `appsettings.json` (o use variables de entorno en producción):

```jsonc
{
  "ConnectionStrings": {
    "LotteryDb": "Host=localhost;Database=lottery;Username=postgres;Password=SU_CONTRASEÑA"
  },
  "BitcoinRpc": {
    "Host": "127.0.0.1",       // IP del nodo Bitcoin
    "Port": 8332,               // Puerto RPC
    "Username": "rpcuser",      // Usuario RPC
    "Password": "rpcpassword",  // Contraseña RPC
    "MinConfirmations": 3       // Confirmaciones mínimas para el pago
  },
  "Lottery": {
    "TicketPriceBtc": 0.001,
    "MaxTicketsPerWallet": 5,
    "OwnerWalletAddress": "bc1q_DIRECCION_PROPIETARIO",
    "DepositWalletAddress": "bc1q_DIRECCION_DEPOSITO",
    "AdminApiKey": "GENERE_UNA_CLAVE_SEGURA",
    "OwnerCutPercent": 0.05,
    "MainWinnerPercent": 0.70,
    "AdditionalWinnersPercent": 0.25,
    "AdditionalWinnerThreshold": 500,
    "PayoutMaxRetries": 3
  }
}
```

> ⚠️ **Nunca suba credenciales reales al repositorio.** Use `dotnet user-secrets` o variables de entorno:
> ```bash
> export BitcoinRpc__Username=rpcuser
> export BitcoinRpc__Password=rpcpassword
> export Lottery__AdminApiKey=mi-clave-secreta
> ```

### 2. Crear la base de datos

```bash
cd JanIvanProject.Api
dotnet ef migrations add InitialCreate
dotnet ef database update
```

### 3. Ejecutar la API

```bash
dotnet run --project JanIvanProject.Api
```

La API se inicia en `https://localhost:7201`. Documentación Swagger: `https://localhost:7201/swagger`.

### 4. Endpoints de la API

| Método | Endpoint                           | Autenticación | Descripción                                  |
|--------|------------------------------------|---------------|----------------------------------------------|
| POST   | `/api/buy-ticket`                  | —             | Comprar boletos con una tx BTC verificada     |
| GET    | `/api/user-status?walletAddress=`  | —             | Estado: boletos comprados y cuota restante    |
| GET    | `/api/pot`                         | —             | Valor actual del pozo y fecha del sorteo      |
| GET    | `/api/history`                     | —             | Historial de sorteos y ganadores              |
| POST   | `/api/draw`                        | `X-Api-Key`   | Sorteo manual (solo administrador)            |

### 5. Ejemplos de uso

**Comprar un boleto:**
```bash
curl -X POST https://localhost:7201/api/buy-ticket \
  -H "Content-Type: application/json" \
  -d '{
    "walletAddress": "bc1qSU_BILLETERA",
    "transactionId": "HASH_DE_TRANSACCION",
    "count": 1
  }'
```

**Consultar estado del usuario:**
```bash
curl "https://localhost:7201/api/user-status?walletAddress=bc1qSU_BILLETERA"
```

**Consultar el pozo:**
```bash
curl https://localhost:7201/api/pot
```

**Ejecutar sorteo (admin):**
```bash
curl -X POST https://localhost:7201/api/draw \
  -H "X-Api-Key: SU_CLAVE_ADMIN"
```

### 6. Sorteo automático

El `DrawSchedulerService` se ejecuta automáticamente. El **último día de cada mes a las 23:55 UTC**:
1. Reúne todos los boletos verificados no sorteados
2. Selecciona ganadores con un generador criptográficamente seguro
3. Envía pagos BTC vía RPC (con reintentos en caso de fallo)

### 7. Reglas de selección de ganadores

| Condición          | Premio principal | Ganadores adicionales              | Propietario |
|--------------------|------------------|------------------------------------|-------------|
| < 500 boletos      | 95%              | —                                  | 5%          |
| ≥ 500 boletos      | 70%              | 1 por cada 500, comparten 25%      | 5%          |

---

## 📁 Project Structure / Структура проекта / Estructura del proyecto

```
JanIvanProject.Api/
├── Controllers/
│   └── LotteryController.cs           # API endpoints
├── Data/
│   └── LotteryDbContext.cs             # EF Core DbContext
├── Filters/
│   └── AdminApiKeyAttribute.cs         # X-Api-Key auth filter
├── Middleware/
│   └── RateLimitingMiddleware.cs        # 60 req/min per IP
├── Models/
│   ├── Config/
│   │   ├── BitcoinRpcSettings.cs        # RPC connection settings
│   │   └── LotterySettings.cs           # Lottery rules & keys
│   ├── Dto/                             # Request / Response objects
│   │   ├── BuyTicketRequest.cs
│   │   ├── BuyTicketResponse.cs
│   │   ├── DrawResponse.cs
│   │   ├── HistoryResponse.cs
│   │   ├── PotResponse.cs
│   │   └── UserStatusResponse.cs
│   └── Entities/                        # Database entities
│       ├── User.cs
│       ├── Ticket.cs
│       ├── Transaction.cs
│       ├── DrawResult.cs
│       └── DrawWinner.cs
├── Services/
│   ├── IBitcoinRpcService.cs            # Bitcoin node RPC interface
│   ├── BitcoinRpcService.cs             # JSON-RPC implementation
│   ├── ITicketService.cs                # Ticket purchase interface
│   ├── TicketService.cs                 # Buy, verify, manage tickets
│   ├── IDrawService.cs                  # Draw interface
│   ├── DrawService.cs                   # Winner selection (crypto RNG)
│   ├── IPayoutService.cs                # Payout interface
│   ├── PayoutService.cs                 # BTC payouts with retry
│   └── DrawSchedulerService.cs          # Monthly auto-draw background job
├── Program.cs                           # DI & middleware pipeline
├── appsettings.json                     # Configuration
└── JanIvanProject.Api.csproj
```
