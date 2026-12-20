# Завантаження комплекту до GitHub

Репозиторій: https://github.com/adminlom/DOCX-Compressor

1. Розпакуйте архів у нову папку. Не завантажуйте сам ZIP.
2. Відкрийте репозиторій, натисніть **Add file → Upload files**.
3. Перетягніть **вміст** розпакованої папки (включно з папкою `.github`, `src`, `tests`, `docs` і трьома Markdown-файлами), а не папку-контейнер.
4. Переконайтеся, що `.github/workflows/build.yml` є серед файлів і розміщений у корені репозиторію саме за цим шляхом.
5. Існуючі LICENSE (MIT) та .gitignore (VisualStudio) залиште; README.md буде оновлено.
6. Commit message: `Add DOCX Compressor preview source and CI tests`.
7. Оберіть commit до main (або окрему гілку та pull request, якщо GitHub вимагає), перевірте список файлів та підтвердьте.
8. Вкладка **Actions → Build and test Windows EXE**. Дочекайтеся завершення першого запуску.
9. У разі успіху відкрийте запуск, у розділі Artifacts завантажте DOCX-Compressor-unsigned-preview.
10. Розпакуйте артефакт. Перед першим локальним тестом перевірте SHA-256 командою PowerShell:
    ```powershell
    Get-FileHash -LiteralPath .\DocxCompressor.exe -Algorithm SHA256
    ```
    Порівняйте з SHA256SUMS.txt з того ж артефакту. Це перевірка цілісності, не цифровий підпис.
11. Повідомте про результат GitHub Actions, включно з помилками (якщо є). Не публікуйте версію як стабільну, доки не виконані ручні перевірки.

Якщо веб-інтерфейс не підхоплює папку `.github`, створіть файл через **Add file → Create new file** з назвою `.github/workflows/build.yml`, вставте його текст з архіву та збережіть. Аналогічно для `.github/dependabot.yml`. Не створюйте дублів.

Перший артефакт **не підписано**, він призначений лише для тестування, не для остаточного широкого розповсюдження. Не вимикайте захист Windows.
