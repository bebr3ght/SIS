# Шпаргалка по ECS и конвенциям SS14 / RobustToolbox

## 1. Разделение по проектам
- **`*.Shared`**: компоненты (`Component`), общие системы (`EntitySystem`), сетевые события (`EntityEventArgs` + `[Serializable, NetSerializable]`), общая логика для **Client-Side Prediction**.
- **`*.Server`**: авторитетная симуляция, БД, админ-логи, геймрулы, спавн/удаление без клиентского предсказания.
- **`*.Client`**: XAML / `BoundUserInterface`, визуализаторы, ввод, локальная интерполяция.

## 2. Паттерн `Component` (только данные, без логики)
```csharp
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class ExampleComponent : Component
{
    [DataField, AutoNetworkedField]
    public float Cooldown = 5f;

    [DataField]
    public EntProtoId ActionId = "ActionExample";
}
```
- Класс всегда `sealed partial class <Name>Component : Component`.
- В YAML-прототипах суффикс `Component` опускается (`- type: Example`).
- Для ID прототипов используй `EntProtoId` / `ProtoId<T>`, а не `string`.
- При изменении полей с `[AutoNetworkedField]` в `Shared`/`Server` обязательно вызывай `Dirty(ent)`.

## 3. Паттерн `EntitySystem` (только логика, без состояния)
```csharp
public sealed class ExampleSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ExampleComponent, UseInHandEvent>(OnUseInHand);
    }

    private void OnUseInHand(Entity<ExampleComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        // Логика + Dirty(ent) при изменении сетевых полей
        args.Handled = true;
    }
}
```
- Передавай сущность с компонентом через `Entity<T>` (`ent.Owner`, `ent.Comp`).
- Именуй методы взаимодействий по схеме: `Can...()` → `Try...()` → `Do...()`.
- Проверяй `if (!_timing.IsFirstTimePredicted) return;` для одноразовых эффектов (звуки/спавн в Prediction), чтобы не дублировались.

## 4. Быстрый поиск механики в репозитории
1. **YAML**: ищи по `id:` в `Resources/Prototypes/` (сначала `_SIS`, затем `_Inky`, `_Trauma`, `_Goobstation`, ванила).
2. **Component**: по `type: Foo` в YAML ищи `FooComponent.cs` в `Content.SIS.*` / `Content.*`.
3. **System**: ищи `SubscribeLocalEvent<FooComponent` или `FooSystem.cs`.
4. **Локализация**: ищи ключи в `Resources/Locale/ru-RU/` (для форка — `Resources/Locale/ru-RU/_SIS/`).
5. **Правки апстрима**: ищи `# SIS` / `# SIS-Start`.
