# SMS Test

Решение на `.NET 8` для обоих заданий.

## Состав

- `src/Sms.Test.Contracts` — общие модели и результаты операций.
- `src/Sms.Test.Http` — DLL для HTTP Basic Auth.
- `src/Sms.Test.Grpc` — DLL для gRPC по `sms_test.proto`.
- `src/Sms.Test.ConsoleApp` — консольное приложение с PostgreSQL.
- `src/Sms.Test.WpfApp` — WPF-приложение для переменных среды.
- `src/Sms.Test.MockServer` — локальный mock-сервер для HTTP и gRPC.
- `tests` — unit-тесты.
- `.github/workflows/ci.yml` — сборка и тесты в GitHub Actions.
- `compose.yaml` — PostgreSQL в Docker.

## Требования

- .NET SDK 8.0+
- Docker
- Windows для запуска WPF

## Быстрый запуск

1. Поднять PostgreSQL:

```powershell
docker compose up -d postgres
```

2. Собрать решение:

```powershell
dotnet build Sms.Test.slnx
```

3. Запустить локальный mock-сервер:

```powershell
dotnet run --project .\src\Sms.Test.MockServer\Sms.Test.MockServer.csproj
```

4. В другой консоли запустить приложение из задания №1:

```powershell
dotnet run --project .\src\Sms.Test.ConsoleApp\Sms.Test.ConsoleApp.csproj
```

5. При необходимости запустить WPF-приложение:

```powershell
dotnet run --project .\src\Sms.Test.WpfApp\Sms.Test.WpfApp.csproj
```

## Что делает консольное приложение

- создаёт БД и таблицу, если они отсутствуют;
- получает меню по HTTP;
- сохраняет меню в PostgreSQL;
- печатает блюда в консоль;
- принимает строку заказа вида `A1004292:1;A1004293:0.408`;
- валидирует коды и количества;
- отправляет заказ на сервер;
- выводит `УСПЕХ` или текст ошибки.

По умолчанию используется локальный mock-сервер:

- HTTP: `http://localhost:5000/api/sms`
- gRPC: `http://localhost:5002`

Если нужен реальный сервер, достаточно изменить `appsettings.json`:

- [src/Sms.Test.ConsoleApp/appsettings.json](</C:/Users/alial/Desktop/SMS/src/Sms.Test.ConsoleApp/appsettings.json>)
- [src/Sms.Test.WpfApp/appsettings.json](</C:/Users/alial/Desktop/SMS/src/Sms.Test.WpfApp/appsettings.json>)

## PostgreSQL

Параметры по умолчанию:

- host: `localhost`
- port: `55432`
- database: `sms_test_console`
- username: `postgres`
- password: `postgres`

Строка подключения:

```text
Host=localhost;Port=55432;Username=postgres;Password=postgres;Database=sms_test_console
```

## Логи

- консольное приложение: `test-sms-console-app-yyyyMMdd.log`
- WPF-приложение: `test-sms-wpf-app-yyyyMMdd.log`

Логи создаются в каталоге `logs` рядом с исполняемым файлом проекта.

## Тесты

```powershell
dotnet test Sms.Test.slnx
```

Покрыты:

- модель заказа;
- парсинг строки заказа;
- HTTP-клиент.

## CI

Workflow: [.github/workflows/ci.yml](</C:/Users/alial/Desktop/SMS/.github/workflows/ci.yml>)

Что делает:

- восстанавливает зависимости;
- собирает решение в `Release`;
- запускает unit-тесты.
