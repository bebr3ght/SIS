# Архитектура форка SIS (`c:\_SpaceStation14\SIS`)

> Источник: анализ репозитория через `DeepSeek-V4.1-Flash-1017` (`opencode-local`).

## 1. Иерархия форка и стек
```text
Space Wizards SS14  →  TraumaStation  →  Inky Station  →  SIS (текущий репозиторий)
```
- **Движок**: `RobustToolbox/` (git-сабмодуль).
- **SDK / Язык**: .NET **10.0.100** (`global.json`), **C# 14**, `Nullable: enable`, `TreatWarningsAsErrors: true` (`MSBuild/Content.props`).
- **Решение**: `SpaceStation14.slnx` (конфигурации `Debug`, `DebugOpt`, `Release`, `Tools`).
- **БД**: EF Core 10.0.6 / Npgsql 10.0.0 (`Directory.Packages.props`).
- **Bootstrap**: `RUN_THIS.py` → `BuildChecker/git_helper.py`.
- **Pre-commit**: `.pre-commit-config.yaml` проверяет license-headers для `Content.(Trauma|Goobstation|Lavaland|Medical).*`, а также YAML/JSON/XAML (`Content.SIS.*` в фильтр заголовков пока не включены).

## 2. Слои решения (`SpaceStation14.slnx`)
- `/Content.Game/SIS/` — `Content.SIS.{Client,Common,Server,Shared}` (собственный слой форка, 25 файлов)
- `/Content.Game/Inky/` — `Content.Inky.{Client,Common,Server,Shared}`
- `/Content.Game/Trauma/` — `Content.Trauma.*`
- `/Content.Game/Goobstation/` — `Content.Goobstation.*` + `Content.Goobstation.UIKit`
- `/Content.Game/Lavaland/` — `Content.Lavaland.*`
- `/Content.Game/Medical/` — `Content.Medical.*`
- `/Content.Game/Wizden/` — базовый `Content.{Client,Common,Server,Shared}`

### Граф зависимостей `Content.SIS.*`
```text
Content.SIS.Common  → Content.Common
Content.SIS.Shared  → Content.Inky.Shared → Content.Shared
Content.SIS.Server  → Content.SIS.Shared, Content.Inky.Server, Content.Server
Content.SIS.Client  → Content.SIS.Shared, Content.Inky.Client, Content.Client
```
Исполняемыми проектами являются **`Content.SIS.Server`** и **`Content.SIS.Client`** (`Program.cs` → `ContentStart.Start(args)`), упаковщик (`Content.Packaging`) ищет именно их.

## 3. Подсистемы `Content.SIS.*` и ресурсы `_SIS`
- **Respawn**: `Content.SIS.Shared/Respawn/` (`RespawnComponent`, `RespawnMemoryComponent.cs` → `RespawnStatusComponent`, `SharedRespawnSystem`), `Content.SIS.Server/Respawn/RespawnSystem.cs`, `Content.SIS.Client/Respawn/` (`RespawnBoundUserInterface`, `RespawnWindow`).
- **PsiPka**: `PsiPkaComponent`, `PsiPkaSystem`, прототипы `Resources/Prototypes/_SIS/Entities/Objects/Weapons/Basic/psipka.yml`.
- **Administration**: `SIS_AdminVerbSystem`, `SIS_AdminVerbSystem.Antag.cs`.
- **LowPop**: `AutoDebugSmes`, CVar-ы в `Content.SIS.Common/CCVar/SIS_CVars.cs` (`sis.auto_debug_smes`, `sis.low_pop_limit`, `sis.engi_low_pop_limit`).
- **Ghost**: `SIS_GhostSpriteStateSystem`, `SIS_GhostSpriteStateComponent`.
- **Ресурсы**:
  - `Resources/Prototypes/_SIS/` (54 YAML-файла)
  - `Resources/Locale/ru-RU/_SIS/` (44 `.ftl`-файла) + `__Sputnik-ent/_SIS/` (утилита `Tools/_Sputnik/sputnik-core`)
  - `Resources/Textures/_SIS/`
  - Правки апстрима помечены комментариями `# SIS` или `# SIS-Start` … `# SIS-End`.

## 4. Известные риски и пробелы (для будущих задач)
- **Тесты**: в `Content.SIS.*` 0% покрытия (нет тестов в `Content.Tests` и `Content.IntegrationTests/Tests/_SIS/`).
- `SIS_AdminVerbSystem.Antag.cs`: рандом выбирается при построении верба, а не в `Act`; нет проверки `HasComp<InsurgencyRuleComponent>`.
- `LowPop/AutoDebugSmes.cs`: `_timer` копится при выключенном CVar; `EnsureComp<BatteryComponent>` применяется ко всем СМЕСам без проверки сети/состояния.
- `PsiPkaComponent.cs`: `StrikeAction` как `string` вместо `EntProtoId`, нет `[AutoNetworkedField]` у `strikeActionEntity`.
- `RespawnWindow.xaml.cs`: `RequestButton.Disabled` не сбрасывается обратно в `true`.
- `Server/Respawn/RespawnSystem.cs`: в `OnRespawnRequest` проверяется только кулдаун.
