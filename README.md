# Desktop Icons Hider

A small Windows utility that temporarily hides desktop icons before recording video or taking screenshots, then restores them to their original positions. Chosen icons stay on the desktop.

**[Русская версия ниже ↓](#скрытие-ярлыков)**

![Main window (English)](docs/screenshot-en.png)

## Features

- Check icons to keep them; everything unchecked is hidden.
- Files, folders and shortcuts are only moved to a service folder — nothing is deleted.
- Exact icon positions are saved and restored.
- Works with both personal and shared (`C:\Users\Public\Desktop`) desktop items; Windows system icons (Recycle Bin, This PC) are untouched.
- Change the hidden set without ending the session: hidden icons appear in the list unchecked.
- Global hotkey **Ctrl+Alt+H** to hide unselected icons or restore everything.
- Tray icon with quick actions.
- Bilingual interface (Russian / English), switched in the tray menu under **Settings → Language** or with `--lang=en|ru`.
- Automatic recovery: if the app crashes or the PC restarts while icons are hidden, the next launch restores them.
- Portable: no installation, single exe, .NET Framework 4.x (included in Windows 10/11).

## Download

Grab the latest exe from the [Releases](../../releases) page:

- `DesktopIconsHider.exe` - English file name
- `Skrytie-yarlykov.exe` - the same program; GitHub does not accept Cyrillic asset names, so the Russian file name is transliterated (feel free to rename it to `Скрытие ярлыков.exe` after download)

Windows may warn about an unknown publisher because the exe is not code-signed. Click **More info → Run anyway**.

## Usage

1. Run the exe.
2. Check the icons that should **remain** on the desktop.
3. Click **Hide unselected**. The window can minimize to tray.
4. Record your video.
5. Press **Ctrl+Alt+H** or **Restore all** to bring everything back to its place.

While icons are hidden, reopen the window from the tray. The list shows **all** icons: visible ones checked, hidden ones unchecked. Adjust the checkmarks and click **Apply selection** to change what is hidden without ending the session.

Settings live in `%LOCALAPPDATA%\DesktopIconsHider\`:

- `state.dat` — the active session manifest (do not edit or delete while icons are hidden)
- `hidden-…/` — moved files
- `settings.ini` — interface language

## Language

The interface follows the Windows language on first launch (Russian for Russian Windows, English otherwise). You can change it:

- tray menu → **Settings → Language → Русский / English**;
- command line: `DesktopIconsHider.exe --lang=en` (or `ru`);
- `settings.ini`: `lang=en` or `lang=ru`.

## If restoring asks for administrator rights

Shortcuts in the shared desktop folder (`C:\Users\Public\Desktop`) cannot be moved back by a regular process. The app asks for elevation once for all such items. If you decline, the state is kept and the next launch tries again.

## Building

Requires .NET Framework 4.x (csc from `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`).

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The script extracts `icon.ico` from `shell32.dll` (index 94) and builds both `Скрытие ярлыков.exe` and `DesktopIconsHider.exe` (x64) from `DesktopIconsHider.cs`.

## License

[MIT](LICENSE)

---

# Скрытие ярлыков

Небольшая утилита для Windows, которая скрывает на время значки рабочего стола перед записью видео или созданием скриншотов, а затем восстанавливает их в исходное положение. Выбранные значки остаются на рабочем столе.

![Главное окно (русский)](docs/screenshot-ru.png)

## Возможности

- Галочками отмечаете значки, которые нужно оставить; невыбранные скрываются.
- Файлы, папки и ярлыки не удаляются — они временно переносятся в служебную папку.
- Точное расположение значков сохраняется и восстанавливается.
- Учитываются личные и общие (`C:\Users\Public\Desktop`) элементы рабочего стола; системные значки («Корзина», «Этот компьютер») не затрагиваются.
- Можно менять набор скрытых значков, не завершая сессию: скрытые показаны в списке без галочек.
- Глобальная горячая клавиша **Ctrl+Alt+H** — скрыть невыбранные или вернуть всё.
- Значок в трее с быстрыми действиями.
- Двуязычный интерфейс (русский / английский): меню трея **«Настройки» → «Язык»** или флаг `--lang=ru|en`.
- Автовосстановление: если программа упала или ПК перезагрузился при скрытых значках, следующий запуск вернёт их на места.
- Портативность: без установки, один exe, .NET Framework 4.x (входит в Windows 10/11).

## Скачивание

Готовый exe — на странице [Releases](../../releases):

- `DesktopIconsHider.exe` — английское имя файла
- `Skrytie-yarlykov.exe` — та же программа; GitHub не принимает кириллические имена ассетов, поэтому русское имя транслитерировано (после скачивания можно переименовать в `Скрытие ярлыков.exe`)

Windows может предупредить о неизвестном издателе: файл не подписан цифровой подписью. Нажмите **«Подробнее» → «Выполнить в любом случае»**.

## Использование

1. Запустите exe.
2. Галочками отметьте значки, которые должны **остаться** на рабочем столе.
3. Нажмите **«Скрыть невыбранные»**. Окно может свернуться в трей.
4. Запишите видео.
5. Нажмите **Ctrl+Alt+H** или **«Вернуть всё»**, чтобы вернуть значки на места.

Пока значки скрыты, окно можно снова открыть из трея. В списке будут **все** значки: видимые с галочками, скрытые без галочек. Меняйте галочки и нажимайте **«Применить выбор»** — состав скрытых изменится без завершения сессии.

Настройки хранятся в `%LOCALAPPDATA%\DesktopIconsHider\`:

- `state.dat` — манифест активной сессии (не редактируйте и не удаляйте, пока значки скрыты)
- `hidden-…/` — перенесённые файлы
- `settings.ini` — язык интерфейса

## Язык

При первом запуске интерфейс следует языку Windows (русский для русской Windows, иначе английский). Сменить язык можно:

- в меню трея → **«Настройки» → «Язык» → Русский / English**;
- в командной строке: `Скрытие ярлыков.exe --lang=ru` (или `en`);
- в `settings.ini`: `lang=ru` или `lang=en`.

## Если при возврате запрашиваются права администратора

Ярлыки из общей папки рабочего стола (`C:\Users\Public\Desktop`) обычный процесс вернуть не может. Программа один раз запрашивает повышение прав сразу на все такие элементы. Если запрос отклонить, состояние сохранится, и следующий запуск попробует снова.

## Сборка

Требуется .NET Framework 4.x (csc из `%WINDIR%\Microsoft.NET\Framework64\v4.0.30319`).

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Скрипт извлекает `icon.ico` из `shell32.dll` (индекс 94) и собирает `Скрытие ярлыков.exe` и `DesktopIconsHider.exe` (x64) из `DesktopIconsHider.cs`.

## Лицензия

[MIT](LICENSE)
