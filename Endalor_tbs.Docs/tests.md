# Тесты — за 5 минут

## Запустить
1. Открыть `Endalor_tbs.Unity` в Unity 6.3.
2. **Window → General → Test Runner → EditMode → Run All.** Сцена не нужна, всё за пару секунд.

Из cmd (Unity закрыт; путь к редактору — свой):
```
"C:\Program Files\Unity\Hub\Editor\6000.3.25f1\Editor\Unity.exe" -batchmode -projectPath Endalor_tbs.Unity -runTests -testPlatform EditMode -testResults TestResults.xml
```
Результат — `Endalor_tbs.Unity\TestResults.xml` (код выхода 0 — всё зелёное).

## Что где
Сборка `Endalor.Core.Tests` (`Assets/_Project/Develop/Tests/Core/`), проверяет `Endalor.Core` (`Develop/Core/`).

| Папка тестов | Что проверяет | Код |
|---|---|---|
| `CoreAssemblyTests` | Core не ссылается на UnityEngine/UnityEditor | `Core.asmdef` |
| `Rng/` | PCG32: эталон из pcg-c-basic, одинаковый seed → одинаковая последовательность, диапазоны без смещения, сохранение состояния | `Core/Rng/` (ADR 0002) |
| `Units/` | загрузка `Resources/Data/Units/units_test.json` (TestUnit_A/B/C), ошибки данных со строкой | `Core/Units/` (ADR 0005) |
| `Journal/` | **журнал из 10+ команд → файл → чтение → воспроизведение = то же состояние**; эталон текста формата | `Core/Common/Journal/`, `Core/Map/Commands/MapCommandCodecs.cs` |
| `Map/` | формат карты, стоимость шагов, A*, движение, подбор, туман, воспроизведение | `Core/Map/` (`world_map.md`) |
| `Support/` | помощники: маленькие карты, запись событий, сравнение состояний | — |

## Правила
- Новое правило — сначала тест, потом код (CLAUDE.md).
- Тест-эталон упал (`Pcg32Tests` с эталонной последовательностью, `Serialize_IsStableText`) — значит, сломана
  совместимость сохранений/журналов. Не «чинить» эталон, а разобраться: это осознанная смена формата (новая версия) или ошибка.
