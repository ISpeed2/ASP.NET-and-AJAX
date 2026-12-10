# Экзамен по ASP.NET — билет 5

[ASPEND — сервис загрузки и скачивания файлов](ASPEND/README.md).

Код проекта находится в папке **ASPEND**.

## Запуск

Нужен .NET SDK 10. Из корня репозитория:

```bash
dotnet run --project ASPEND
```

Открыть http://localhost:5055.

Реализованы загрузка JPG/PNG/PDF до 5 МБ, список файлов и скачивание. Инструкция и примеры запросов — в [README проекта](ASPEND/README.md).

## Скриншоты

[Все скриншоты проекта](ASPEND/README.md#скриншоты).

![Загрузка и скачивание файлов](ASPEND/screenshots/uploaded.png)

![Проверка ограничения размера](ASPEND/screenshots/size-limit.png)
