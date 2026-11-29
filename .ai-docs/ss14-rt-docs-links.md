# Ссылки на документацию RobustToolbox, SS14 и SS220

> Все ссылки проверены на доступность (HTTP 200). Устаревшие домены `robusttoolbox.com`, `robusttoolbox.net` и `docs.spacestation14.com/api/` не работают.

## 1. Главные хабы
- **The Robust Book (официальная документация SS14/RT)**: https://docs.spacestation14.com/
- **Исходники документации (Markdown для поиска)**: https://github.com/space-wizards/docs
- **Документация SS220 (RU, введение в разработку)**: https://serbiastrong-220.github.io/ss220-docs/development/dev-introduction/
- **Исходники документации SS220**: https://github.com/SerbiaStrong-220/ss220-docs

## 2. RobustToolbox (движок)
Базовый префикс: `https://docs.spacestation14.com/en`
- **ECS (читать первым)**: https://docs.spacestation14.com/en/robust-toolbox/ecs.html
- **Координаты, Transform, Физика, Сетки**:
  - https://docs.spacestation14.com/en/robust-toolbox/coordinate-systems.html
  - https://docs.spacestation14.com/en/robust-toolbox/transform/entity-coordinates.html
  - https://docs.spacestation14.com/en/robust-toolbox/transform/physics.html
  - https://docs.spacestation14.com/en/robust-toolbox/transform/grids.html
- **Сеть, IoC, Сериализация**:
  - https://docs.spacestation14.com/en/robust-toolbox/netcode/net-entities.html
  - https://docs.spacestation14.com/en/robust-toolbox/netcode/connection-sequence.html
  - https://docs.spacestation14.com/en/robust-toolbox/ioc.html
  - https://docs.spacestation14.com/en/robust-toolbox/serialization.html
  - https://docs.spacestation14.com/en/robust-toolbox/partial-prototypes.html
- **UI и рендеринг**:
  - https://docs.spacestation14.com/en/robust-toolbox/user-interface.html
  - https://docs.spacestation14.com/en/robust-toolbox/user-interface/containers.html
  - https://docs.spacestation14.com/en/robust-toolbox/rendering/shaders.html
  - https://docs.spacestation14.com/en/robust-toolbox/rendering/sprites-and-icons.html
  - https://docs.spacestation14.com/en/robust-toolbox/rendering/lighting-and-fov.html
- **Toolshed и сборка**:
  - https://docs.spacestation14.com/en/robust-toolbox/toolshed.html
  - https://docs.spacestation14.com/en/robust-toolbox/toolshed/toolshed-and-scsi.html
  - https://docs.spacestation14.com/en/robust-toolbox/build-configurations.html
  - https://docs.spacestation14.com/en/robust-toolbox/preprocessor-defines.html
- **Репозиторий RobustToolbox**: https://github.com/space-wizards/RobustToolbox

## 3. Space Station 14: практика и конвенции
Базовый префикс: `https://docs.spacestation14.com/en`
- **Настройка среды**: https://docs.spacestation14.com/en/general-development/setup/setting-up-a-development-environment.html
- **SS14 By Example**:
  - Введение: https://docs.spacestation14.com/en/ss14-by-example/introduction-to-ss14-by-example.html
  - Первый предмет: https://docs.spacestation14.com/en/ss14-by-example/adding-a-simple-bikehorn.html
  - Сеть: https://docs.spacestation14.com/en/ss14-by-example/basic-networking-and-you.html
  - Предсказание (Prediction): https://docs.spacestation14.com/en/ss14-by-example/prediction-guide.html
  - UI (BUI/XAML): https://docs.spacestation14.com/en/ss14-by-example/ui-and-you.html
  - UI Cookbook: https://docs.spacestation14.com/en/ss14-by-example/ui-and-you/ui-cookbook.html
  - UI Survival Guide: https://docs.spacestation14.com/en/ss14-by-example/ui-survival-guide.html
  - Динамичные спрайты: https://docs.spacestation14.com/en/ss14-by-example/making-a-sprite-dynamic.html
  - Локализация (Fluent): https://docs.spacestation14.com/en/ss14-by-example/fluent-and-localization.html
- **Конвенции, YAML и отладка**:
  - https://docs.spacestation14.com/en/general-development/tips/yaml-crash-course.html
  - https://docs.spacestation14.com/en/general-development/codebase-info/codebase-organization.html
  - https://docs.spacestation14.com/en/general-development/codebase-info/conventions.html
  - https://docs.spacestation14.com/en/general-development/codebase-info/pull-request-guidelines.html
  - https://docs.spacestation14.com/en/general-development/tips/debugging-tools.html
  - https://docs.spacestation14.com/en/general-development/tips/forking.html
- **Репозиторий SS14**: https://github.com/space-wizards/space-station-14
- **VS Code расширение Robust YAML**: https://marketplace.visualstudio.com/items?itemName=slava0135.robust-yaml

## 4. Шпаргалка «Задача → Ссылка»
| Задача | Что открыть |
|---|---|
| Написать `Component` + `EntitySystem` + сеть | `ecs.html` → `basic-networking-and-you.html` → `prediction-guide.html` |
| Сделать UI-окно (`BoundUserInterface` / XAML) | `user-interface.html` → `ui-and-you.html` → `ui-cookbook.html` |
| Добавить YAML-прототип и локализацию `.ftl` | `yaml-crash-course.html` → `fluent-and-localization.html` |
| Понять структуру проекта и правила кода | `codebase-organization.html` → `conventions.html` → `ss220-docs/development/dev-introduction/` |
| Отладка / профилирование / Toolshed | `debugging-tools.html` → `toolshed.html` |
