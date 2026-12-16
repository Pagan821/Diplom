# setup.ps1 — подготовка проекта CinemaAggregator на новом компьютере
$ErrorActionPreference = "Stop"

Write-Host "=== Проверка окружения ===" -ForegroundColor Cyan

# 1. Проверка .NET SDK
try {
    $dotnetVersion = dotnet --version
    Write-Host "[OK] .NET SDK: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "[ОШИБКА] .NET SDK не установлен. Скачайте с https://dotnet.microsoft.com/download/dotnet/8.0" -ForegroundColor Red
    exit 1
}

# 2. Проверка PostgreSQL (порт 5432)
Write-Host "`n=== Проверка PostgreSQL ===" -ForegroundColor Cyan
$pg = Test-NetConnection -ComputerName 127.0.0.1 -Port 5432 -WarningAction SilentlyContinue
if ($pg.TcpTestSucceeded) {
    Write-Host "[OK] PostgreSQL слушает порт 5432" -ForegroundColor Green
} else {
    Write-Host "[ВНИМАНИЕ] PostgreSQL не отвечает на 127.0.0.1:5432." -ForegroundColor Yellow
    Write-Host "  Установите PostgreSQL и запустите службу (services.msc -> postgresql-x64-XX)." -ForegroundColor Yellow
}

# 3. Проверка appsettings.json
Write-Host "`n=== Проверка конфигурации ===" -ForegroundColor Cyan
if (Test-Path "appsettings.json") {
    $cfg = Get-Content "appsettings.json" -Raw | ConvertFrom-Json
    if ($cfg.YooKassa.ShopId -like "your_*" -or [string]::IsNullOrWhiteSpace($cfg.YooKassa.ShopId)) {
        Write-Host "[ВНИМАНИЕ] В appsettings.json не заполнены YooKassa:ShopId/SecretKey." -ForegroundColor Yellow
        Write-Host "  Создайте appsettings.Development.json со своими тестовыми ключами." -ForegroundColor Yellow
    } else {
        Write-Host "[OK] Ключи YooKassa заполнены" -ForegroundColor Green
    }
    if ($cfg.ConnectionStrings.DefaultConnection -match "Password=postgres") {
        Write-Host "[ВНИМАНИЕ] Пароль БД в строке подключения = 'postgres' (по умолчанию). Проверьте." -ForegroundColor Yellow
    }
} else {
    Write-Host "[ОШИБКА] appsettings.json не найден." -ForegroundColor Red
    exit 1
}

# 4. Восстановление пакетов
Write-Host "`n=== Восстановление NuGet-пакетов ===" -ForegroundColor Cyan
dotnet restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "[ОШИБКА] dotnet restore завершился с ошибкой." -ForegroundColor Red
    exit 1
}

# 5. Сборка
Write-Host "`n=== Сборка проекта ===" -ForegroundColor Cyan
dotnet build --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "[ОШИБКА] Сборка не удалась." -ForegroundColor Red
    exit 1
}

Write-Host "`n=== Готово ===" -ForegroundColor Green
Write-Host "Следующие шаги:" -ForegroundColor Cyan
Write-Host "  1. Убедитесь, что база cinema_db создана в pgAdmin (или выполните SQL ниже)."
Write-Host "  2. Запустите сервер: dotnet run"
Write-Host "  3. Откройте Swagger: http://localhost:5000/swagger"
Write-Host ""
Write-Host "SQL для создания базы и тарифов (выполните в pgAdmin -> Query Tool):" -ForegroundColor Cyan
Write-Host @'
CREATE DATABASE cinema_db;
'@
Write-Host ""
Write-Host "После создания базы сервер сам создаст таблицы (EnsureCreated)."
Write-Host "Затем добавьте тарифы:"
Write-Host @'
INSERT INTO "SubscriptionPlans" ("Id", "Name", "Price", "DurationDays", "Description", "CoveredPlatformsJson", "IsActive")
VALUES
(gen_random_uuid(), 'Базовая',  299.00, 30, 'Доступ к 1 сервису',   '["Кинопоиск"]',              true),
(gen_random_uuid(), 'Стандарт', 499.00, 30, 'Доступ к 2 сервисам', '["Кинопоиск","IVI"]',        true),
(gen_random_uuid(), 'Премиум',  799.00, 30, 'Доступ к 3 сервисам', '["Кинопоиск","IVI","Okko"]', true);
'@