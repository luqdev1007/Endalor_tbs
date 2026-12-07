# Архитектура Endalor_tbs

Состояние на **2026-12-07**, ветка `docs/p0-foundation`. Основа — проект курса ArcherDefense, ветка `06-save-load`.
Описано только то, что есть в коде. Неясное помечено **?**.

Все пути ниже — относительно `Endalor_tbs.Unity/Assets/_Project/`, если не указано иное.

---

## 1. Обзор

### 1.1. Окружение
- Редактор: `6000.3.25f1` (`Endalor_tbs.Unity/ProjectSettings/ProjectVersion.txt`).
- Пакеты (`Endalor_tbs.Unity/Packages/manifest.json`):
  - `jp.hadashikick.vcontainer` 1.19.0 (OpenUPM) — DI;
  - `com.cysharp.unitask` — git-URL **без тега** (версия не закреплена, см. `refactor_notes.md`);
  - `com.unity.nuget.newtonsoft-json` 3.2.2 — сериализация сохранений;
  - `com.unity.inputsystem` 1.20.0 — отладочный ввод;
  - `com.unity.render-pipelines.universal` 17.7.0 — URP (ассеты в `Assets/Settings/`: `PC_*`, `Mobile_*`);
  - `com.unity.test-framework` 1.8.0 — установлен, тестов пока нет;
  - `com.coplaydev.unity-mcp` `#v10.3.0` — MCP for Unity;
  - `com.unity.pipeline` 0.7.0-exp.1 — экспериментальный, назначение **?**.

### 1.2. Папки
```
Assets/_Project/
  Content/
    Scenes/          Bootstrap, MainMenu, Gameplay, LevelMapStub, Empty, WorldMap
    WorldMap/        материал и конфиг вида стратегической карты
    Gameplay/        Characters/, Environment/ — пусто
    UI/, _Common/    пусто
  Develop/
    Core/            Endalor.Core — игровая логика без UnityEngine (сейчас: карта)
    Tests/Core/      Endalor.Core.Tests — EditMode-тесты Core
    Editor/          _Project.Editor — меню Tools/Endalor_tbs
    Runtime/
      App/           Bootstrap, MainMenu, Gameplay, Navigation, Root, WorldMap, Common — сборка приложения, скоупы, вид карты
      Infrastructure/  _Project.Infrastructure — сцены, Flow, конфиги, сохранение
      Meta/          кошелёк, прогресс, PlayerData
      Gameplay/Features/  пусто
      Utils/         _Project.Utils — только asmdef, кода нет
  Resources/Configs/ GameNavigationConfig.asset
  Resources/Data/Units/  (план P0) JSON юнитов — см. раздел 6
  Resources/Data/Maps/   текстовые карты (формат — world_map.md)
```

### 1.3. Точка входа и порядок инициализации
1. **Корневой скоуп.** `Develop/Runtime/App/Root/VContainerSettings.asset` лежит в Preloaded Assets
   (`ProjectSettings/ProjectSettings.asset`, `preloadedAssets`). Он указывает на
   `Develop/Runtime/App/Root/RootLifetimeScope.prefab` — VContainer создаёт его до первой сцены.
   Регистрации: `Develop/Runtime/App/Root/RootLifetimeScope.cs`.
2. **Сцена Bootstrap.** Первая в Build Settings (`Content/Scenes/Bootstrap.unity`). В редакторе Play всегда
   стартует с неё — `Develop/Editor/EntryPointSceneAutoLoader.cs` (меню `Tools/Endalor_tbs/Play from Bootstrap`).
   На сцене `BootstrapLifetimeScope` (parent не задан явно → родитель — корневой скоуп).
3. **AppBootstrap** (`App/Bootstrap/AppBootstrap.cs`, `IAsyncStartable`):
   - `Application.targetFrameRate = 60`, `vSyncCount = 0`;
   - `FlowRunner.RunAsync("App startup", AppStartupSteps.Build())` — шаги:
     `LoadConfigsStep` (вес 2) → `LoadPlayerDataStep`;
   - `GameNavigation.OpenMainMenu()`.
4. **Переход между сценами** (`App/Navigation/GameNavigation.cs` → `Infrastructure/SceneTransitions/GameTransitionService.cs`):
   - `ScenesService.SwitchToAsync` (`Infrastructure/SceneManagement/ScenesService.cs`): грузит буферную сцену `Empty`,
     выгружает остальные, грузит целевую аддитивно, делает её активной, выгружает «неуправляемые» сцены
     (те, что были открыты до первого перехода, например Bootstrap);
   - аргументы сцены (`IInputSceneArgs`, напр. `GameplayInputSceneArgs(level)`) передаются в скоуп сцены через
     `LifetimeScope.Enqueue` (`Infrastructure/SceneManagement/BuiltInSceneLoader.cs:30`);
   - из скоупа сцены резолвится `ISceneBootstrap` → `InitializeAsync` (свой Flow) → `Run()`.
5. **MainMenu / Gameplay.** `MainMenuBootstrap` / `GameplayBootstrap` запускают шаг-имитацию
   (`*BuildImitationStep`, задержка 1 с) и пишут в лог. Управление — только отладочные клавиши (см. 1.6).

### 1.4. DI-скоупы (VContainer)
| Скоуп | Где | Что регистрирует |
|---|---|---|
| `RootLifetimeScope` | `Develop/Runtime/App/Root/RootLifetimeScope.cs`, префаб рядом | `ISceneLoader`→`BuiltInSceneLoader`, `ScenesService` (buffer = `"Empty"`), `FlowRunner`, `FlowProgressLog`, `GameTransitionService`, `GameNavigation`, `ConfigsProviderService`, `IConfigLoader`→`ResourcesConfigLoader` (словарь тип→путь), `ISaveKeyProvider`, `ISaveMigrator`, `ISaveSerializer`→`JsonSaveSerializer`, `IDataRepository`→`LocalDataRepository`, `SaveLoadService`, `DataProvider<PlayerData>`, entry point `SaveAllDataOnAppLifecycle`, `WalletService`, `PlayerProgressService`, `ApplicationLifecycleNotifier` (MonoBehaviour на новом GameObject, DontDestroyOnLoad) |
| `BootstrapLifetimeScope` | `App/Bootstrap/BootstrapLifetimeScope.cs`, сцена Bootstrap | entry point `AppBootstrap`, `AppStartupSteps`, `FlowStepsFactory`, шаги (Transient) |
| `MainMenuLifetimeScope` | `App/MainMenu/MainMenuLifetimeScope.cs`, сцена MainMenu | `ISceneBootstrap`→`MainMenuBootstrap`, `MainMenuStartupSteps`, `FlowStepsFactory`, шаг, entry point `MainMenuDebugInput` |
| `WorldMapLifetimeScope` | `App/WorldMap/WorldMapLifetimeScope.cs`, сцена WorldMap | `ISceneBootstrap`→`WorldMapBootstrap`, `MapSession` (Core) + `IEventBus`→`UnityEventBus`, вид карты, entry point `WorldMapLoop` (см. `world_map.md`) |
| `GameplayLifetimeScope` | `App/Gameplay/GameplayLifetimeScope.cs`, сцена Gameplay | `ISceneBootstrap`→`GameplayBootstrap`, `GameplayStartupSteps`, `FlowStepsFactory`, шаг, entry point `GameplayDebugInput`; `GameplayInputSceneArgs` приходит через `Enqueue` |

Внедрение везде через конструктор. `[Inject]` в коде нет.

### 1.5. Сервисы
- **Flow** (`Infrastructure/Flow/`): `FlowRunner` выполняет список `FlowStep` (шаг + вес) и пересчитывает прогресс
  через `RangeProgress`. `FlowProgressLog` — временный приёмник прогресса, пишет в лог. `FlowStepsFactory` резолвит шаги из контейнера.
- **Конфиги** (`Infrastructure/ConfigsService/`): `ConfigsProviderService` собирает конфиги со всех `IConfigLoader`.
  Сейчас один загрузчик — `ResourcesConfigLoader` (ScriptableObject из `Resources`). Единственный конфиг —
  `GameNavigationConfig` (`App/Navigation/GameNavigationConfig.cs`, ассет `Resources/Configs/GameNavigationConfig.asset`) — имена сцен.
- **Сцены**: `ScenesService`, `BuiltInSceneLoader`, `GameTransitionService` (см. 1.3).
- **Жизненный цикл приложения** (`Infrastructure/ApplicationStatus/`): `ApplicationLifecycleNotifier` (MonoBehaviour)
  пробрасывает `OnApplicationPause/Focus/Quit` в события интерфейса.
- **Мета** (`Meta/Features/`): `WalletService` (валюты `Gold`, `Diamond`), `PlayerProgressService` (`CurrentLevel`).
  Оба — `IDataHandler<PlayerData>`.

### 1.6. Сцены
| Сцена | Build index | Назначение |
|---|---|---|
| `Bootstrap` | 0 | запуск, `BootstrapLifetimeScope` |
| `MainMenu` | 1 | заглушка меню. Клавиши: Space — в Gameplay, G — +100 золота, H — потратить 50 |
| `Gameplay` | 2 | заглушка уровня. Клавиши: Space — в меню, V — уровень пройден, M/N — загрузить/выгрузить `LevelMapStub` |
| `LevelMapStub` | 3 | временная аддитивная сцена (без скоупа) |
| `Empty` | 4 | буферная сцена переходов |
| `WorldMap` | 5 | прототип стратегической карты; вход — временная кнопка в MainMenu (`world_map.md`) |

### 1.7. Сохранение / загрузка (`Infrastructure/DataManagement/`)
Цепочка: `DataProvider<PlayerData>` → `SaveLoadService` → `ISaveSerializer` + `ISaveKeyProvider` → `IDataRepository`.
- `DataProvider<TData>` держит данные и раздаёт их `IDataHandler<TData>`: `ReadFrom` при загрузке, `WriteTo` перед сохранением.
- `SaveKeyProvider` — ключ файла по типу (`PlayerData` → `"PlayerData"`).
- `JsonSaveSerializer` (Newtonsoft): конверт `{ Version, Data }`, миграции через `SaveMigrator` + `ISaveMigration`
  (цепочка 1, 2, 3… без пропусков; сейчас миграций нет). Несовместимая версия → `IncompatibleSaveException`.
- `LocalDataRepository`: `Application.persistentDataPath/Saves/<key>.json`. Запись через `.tmp` + `File.Replace`
  с `.bak`. Если файл битый — восстановление из `.bak`, битый файл сохраняется как `.corrupted`.
- Загрузка — шаг `LoadPlayerDataStep` при старте. Сохранение — `SaveAllDataOnAppLifecycle` (пауза приложения, выход).
- Модель: `Meta/SaveData/PlayerData.cs` = `ProgressData` + `WalletData`.
- Редактор: `Tools/Endalor_tbs/Delete Saves` (`Develop/Editor/DeleteSavesMenu.cs`).

### 1.8. Editor-инструменты (`Develop/Editor/`)
- `EntryPointSceneAutoLoader` — Play стартует с первой включённой сцены Build Settings (переключатель в EditorPrefs).
- `DeleteSavesMenu` — удаление папки сохранений.

### 1.9. Внешние папки репозитория
- `Endalor_tbs.Build/` — локальные сборки, в репозиторий не попадают (README).
- `Endalor_tbs.Keystore/` — ключи подписи Android, только локально (README).
- `Endalor_tbs.Tools/` — скрипты вне Unity: сборка из командной строки, выгрузка контента, CI (README). Пока пусто.
- `Endalor_tbs.Docs/` — эта документация.

---

## 2. Сборки (asmdef)

| Сборка | Путь | Ссылки | noEngineReferences | Платформы |
|---|---|---|---|---|
| `_Project.Infrastructure` | `Develop/Runtime/Infrastructure/` | VContainer, UniTask (+ Newtonsoft — неявно, через пакет) | false | все |
| `_Project.Utils` | `Develop/Runtime/Utils/` | — | false | все (кода нет) |
| `_Project.Runtime` | `Develop/Runtime/` (App, Meta, Gameplay) | `_Project.Infrastructure`, `_Project.Utils`, `Endalor.Core`, VContainer, Unity.InputSystem, UniTask | false | все |
| `Endalor.Core` | `Develop/Core/` | — (только BCL) | **true** | все (`autoReferenced: false`) |
| `Endalor.Core.Tests` | `Develop/Tests/Core/` | `Endalor.Core`, NUnit, TestRunner | false | Editor, `UNITY_INCLUDE_TESTS` |
| `_Project.Editor` | `Develop/Editor/` | `_Project.Infrastructure` | false | Editor |

```
_Project.Editor ──► _Project.Infrastructure ──► VContainer, UniTask
_Project.Runtime ─► _Project.Infrastructure
                 ─► _Project.Utils
                 ─► Endalor.Core ◄── Endalor.Core.Tests
                 ─► VContainer, UniTask, Unity.InputSystem
```
`Endalor.Core` не ссылается на UnityEngine (`noEngineReferences: true`; проверяет тест `CoreAssemblyTests`).
Core регистрируется в VContainer из скоупа сцены (`WorldMapLifetimeScope`) обычными типами — Core про VContainer не знает.
Тесты: Window → General → Test Runner → EditMode (подробнее — `world_map.md`, раздел «Тесты»).

---

## 3. Подсистемы: оставить / адаптировать / убрать

Логики tower defense (башни, волны, лучники) в ветке `06-save-load` **нет**. Папки `Develop/Runtime/Gameplay/Features/`
и `Content/Gameplay/*` пустые. Если она появится в следующих частях курса — **убрать из ядра** (правило 9).

| Подсистема | Где | Решение | Комментарий |
|---|---|---|---|
| Корневой скоуп + VContainerSettings | `App/Root/` | оставить | слой View; сюда добавится регистрация Core |
| Bootstrap-сцена, `AppBootstrap`, `EntryPointSceneAutoLoader` | `App/Bootstrap/`, `Editor/` | оставить | |
| Flow (`FlowRunner`, шаги, прогресс) | `Infrastructure/Flow/` | оставить | `FlowProgressLog` временный (в коде помечен) |
| Сцены и переходы | `Infrastructure/SceneManagement/`, `SceneTransitions/` | оставить | `LifetimeScope.Find` — см. раздел 4 |
| Навигация `GameNavigation` + SO-конфиг | `App/Navigation/` | оставить | SO как настройка вида — допустимо |
| Конфиги через Resources | `Infrastructure/ConfigsService/` | оставить | игровые данные (юниты) пойдут в JSON Core, не сюда |
| Сохранение (SaveLoad, сериализатор, миграции, репозиторий) | `Infrastructure/DataManagement/` | оставить | когда появится состояние Core — сохранять его через этот механизм; как именно — **?** (после P0) |
| `ApplicationLifecycleNotifier` | `Infrastructure/ApplicationStatus/` | оставить | |
| Кошелёк, прогресс уровней | `Meta/Features/` | адаптировать | мета игрока (вне матча). Валюты: `Gold` — стандартная (награда за игру / донат), `Diamond` → **кубки** (стартовая PvP-мета-валюта: показ в профиле, возможно траты). Ресурсы внутри матча и прогресс героя в кампании — **отдельные** системы, не `WalletService`. Уровни прогресса и их связь — **?** (решает автор) |
| Шаги-имитации `*BuildImitationStep` | `App/*/StartupSteps/` | убрать позже | заменятся настоящими шагами |
| Отладочный ввод `*DebugInput` | `App/MainMenu/`, `App/Gameplay/` | убрать позже | клавиатура, а не ЛКМ/ПКМ; только отладка |
| `LevelMapStub` | `Content/Scenes/` | убрать позже | заглушка курса |
| `_Project.Utils` | `Develop/Runtime/Utils/` | оставить | пустая, на будущее |

---

## 4. Нарушения правил CLAUDE.md в текущем коде

Сборки `Core` пока нет, поэтому правила 2–4 к текущему коду формально не применяются: это слой View/инфраструктуры.
Ниже — то, что надо учитывать при переносе кода в Core или при доработке.

| Правило | Где | Что |
|---|---|---|
| 5: без `Find*` | `Infrastructure/SceneTransitions/GameTransitionService.cs:64` | `LifetimeScope.Find<LifetimeScope>(scene)` — поиск скоупа в сцене (API VContainer, не `FindObjectOfType` напрямую, но по смыслу поиск) |
| 2: статическое изменяемое состояние | `Infrastructure/SceneManagement/BuiltInSceneLoader.cs:30` | `LifetimeScope.Enqueue` — статическая очередь VContainer (в коде учтено, см. комментарий на стр. 48) |
| 2: статика | `Infrastructure/DataManagement/Repository/LocalDataRepository.cs:16` | `public static string FolderPath` (не изменяемое состояние; используется `DeleteSavesMenu.cs:15`) |
| 2: UnityEngine в логике | `Meta/Features/Economy/WalletService.cs:54` | `Mathf.Max` в доменном сервисе |
| 2: UnityEngine в логике | `Infrastructure/DataManagement/SaveLoadService.cs:36, 68` | `Debug.LogWarning/LogError` |
| 2: UnityEngine в логике | `Infrastructure/Flow/FlowRunner.cs:40, 48, 53`; `FlowProgressLog.cs:16, 23, 26`; `RangeProgress.cs:19` | `Debug.*`, `Mathf.*` |
| 2: порядок итерации Dictionary | `Meta/Features/Economy/WalletService.cs:53, 61` | `foreach` по `Dictionary` (порядок на результат не влияет — замечание) |
| 2: порядок итерации Dictionary | `Infrastructure/ConfigsService/ConfigLoader/ResourcesConfigLoader.cs:27` | параллельная загрузка конфигов, порядок не важен — замечание |
| 4: `float` | `Infrastructure/Flow/*` | прогресс загрузки во `float` — не игровая логика, допустимо |
| 8: только ЛКМ/ПКМ | `App/MainMenu/MainMenuDebugInput.cs:36–46`, `App/Gameplay/GameplayDebugInput.cs:40–49` | клавиатура; это отладочный ввод, не игровой |
| — | `App/Gameplay/GameplayDebugInput.cs:47`, `App/Navigation/GameNavigation.cs:49` | `Application.exitCancellationToken` — статический API Unity во View, допустимо |

Не найдено: `[Inject]`, `System.Random`, `UnityEngine.Random`, `Time.*`, `DateTime.Now`, `Guid.NewGuid()`,
`FindObjectOfType`/`FindAnyObjectByType`.

---

## 5. Предложение по сборкам для P0

Существующие сборки курса не переименовываем и не двигаем. Добавляем рядом:

| Сборка | Путь (предложение) | Ссылки | Настройки |
|---|---|---|---|
| `Endalor.Core` | `Develop/Core/` | нет (только BCL) | `noEngineReferences: true`, `autoReferenced: false` |
| `Endalor.Core.Tests` | `Develop/Tests/Core/` | `Endalor.Core`, NUnit (`UnityEngine.TestRunner`, `UnityEditor.TestRunner`) | Editor-only, `defineConstraints: UNITY_INCLUDE_TESTS` |
| View | существующая `_Project.Runtime` | + `Endalor.Core` | — |

Отдельную сборку `View` на P0 не заводим: роль View играет `_Project.Runtime`.

**Подключение Core к DI без VContainer в Core:**
- в Core — обычные классы с конструкторами и интерфейсами (`ICommand`, `ICommandJournal`, `IRandom`, `IEventBus`, загрузчик юнитов);
- во View — установщик (например `App/Root/CoreInstaller.cs` или метод `InstallCore` в `RootLifetimeScope`), который
  регистрирует типы Core через `builder.Register<...>()` / `RegisterInstance`. Core про VContainer не знает;
- реализации, которым нужен Unity (`IEventBus`-адаптер для View, чтение JSON юнитов из `Resources/Data/Units/` как `TextAsset`), — во View,
  Core получает уже строку/поток.

**JSON в Core — ?** Newtonsoft уже в проекте и работает в сохранениях, его не трогаем. Чем Core будет разбирать
JSON юнитов (Newtonsoft через ссылку на DLL, свой простой парсер или разбор во View и передача DTO в Core) — решить при
реализации P0 и записать в ADR.

---

## 6. Что добавить для критериев P0

| Критерий | Что нужно | Где |
|---|---|---|
| Журнал из 10 команд → файл → воспроизведение | `ICommand` (сериализуемые данные), исполнитель команд, журнал (запись/чтение), минимальное состояние для проверки, тест «записать → прочитать → проиграть → состояние совпадает» | `Endalor.Core`, `Endalor.Core.Tests` |
| Детерминированный RNG с seed | свой `IRandom` на PCG32 (см. `adr/0002-rng-pcg32.md`), передаётся явно, состояние сериализуемо; тест: одинаковый seed → одинаковая последовательность | `Endalor.Core`, тесты |
| 3 тестовых юнита из JSON | модель юнита (id, тир, HP, атака, размер 1/2/4, инициатива), загрузчик, `TestUnit_A/B/C`; тест загрузки | `Endalor.Core`; JSON — `Resources/Data/Units/` (там же, где будут реальные юниты, первыми — люди) |
| Core не ссылается на UnityEngine | `noEngineReferences: true` + пустые `references` | asmdef `Endalor.Core` |
| Автор за 5 минут запускает тесты | раздел «Как запустить тесты» (Window → General → Test Runner → EditMode) + команда для cmd через `-runTests` | `Endalor_tbs.Docs/` или `Endalor_tbs.Tools/` |

**Где лежат данные юнитов:** `Assets/_Project/Resources/Data/Units/`.
- Почему `Resources`, а не `StreamingAssets`: так же устроены конфиги (`Resources/Configs`), `TextAsset` читается одинаково
  в редакторе и в сборке, включая Android (из `StreamingAssets` на Android файл читается только через `UnityWebRequest`).
- View загружает `TextAsset` и отдаёт `Core` строку. Core про `Resources` не знает.
- EditMode-тесты читают тот же файл по пути из проекта — отдельной копии данных для тестов нет.
- Разбиение на файлы — по фракциям: `units_test.json` (`TestUnit_A/B/C`, P0), затем `units_imperia.json`,
  позже `units_neutrals.json`, `units_demons.json`. Точные имена файлов — при реализации.
  Тестовые юниты попадут в сборку; убрать их или перенести — запись в `refactor_notes.md`.


---

## 7. Пополняется по ходу курса

Каждая новая часть курса — новая запись: что пришло, куда перенесено, что адаптировано, что отброшено.

### 2026-12-07 — ветка курса `06-save-load`
- **Пришло:** bootstrap через VContainer (корневой префаб + скоупы сцен), Flow-раннер со шагами и прогрессом,
  сервис сцен с буферной сценой и аргументами сцены, конфиги из Resources, сохранение JSON с версиями,
  миграциями и бэкапом, мета (кошелёк, прогресс), editor-меню.
- **Перенесено:** весь проект целиком как основа (переименован ArcherDefense → Endalor_tbs).
- **Адаптировано:** понижение до Unity 6.3 (см. `adr/0001-foundation.md`).
- **Отброшено:** —
- **Нарушения/долги:** см. раздел 4 и `refactor_notes.md`.

### Шаблон записи
```
### ГГГГ-ММ-ДД — ветка курса `NN-name`
- **Пришло:**
- **Перенесено:**
- **Адаптировано:**
- **Отброшено:**
- **Нарушения/долги:**
```
