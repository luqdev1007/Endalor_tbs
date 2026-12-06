using System;
using _Project.Develop.Runtime.App.WorldMap.CameraControl;
using Endalor.Core.Common;
using Endalor.Core.Map;
using Endalor.Core.Map.Commands;
using Endalor.Core.Map.Events;
using UnityEngine;

namespace _Project.Develop.Runtime.App.WorldMap.Hero
{
    /// <summary>
    /// Ведёт героя по маршруту: пока Core говорит «движется», после анимации каждого шага посылает HeroStepCommand.
    /// Анимацию запускает событие HeroStepped — вид следует за ядром, а не наоборот (ADR 0004).
    /// </summary>
    public sealed class HeroMovementDriver : IDisposable
    {
        private readonly MapSession _session;
        private readonly HeroView _hero;
        private readonly StrategyCameraController _camera;
        private readonly UnityEventBus _eventBus;
        private readonly MapGridLayout _layout;

        private IDisposable _subscription;

        public HeroMovementDriver(MapSession session, HeroView hero, StrategyCameraController camera,
            UnityEventBus eventBus, MapGridLayout layout)
        {
            _session = session;
            _hero = hero;
            _camera = camera;
            _eventBus = eventBus;
            _layout = layout;
        }

        /// <summary>Герой идёт или доигрывается анимация шага.</summary>
        public bool IsBusy => _session.State.IsMoving || _hero.IsAnimating;

        public void Initialize() => _subscription = _eventBus.Subscribe<HeroStepped>(OnHeroStepped);

        public void Tick(float deltaTime)
        {
            _hero.Tick(deltaTime);

            if (_hero.IsAnimating || !_session.State.IsMoving)
                return;

            CommandResult result = _session.Execute(new HeroStepCommand());

            if (!result.IsSuccess)
                Debug.LogWarning($"Шаг героя отклонён: {result.Error}");
        }

        /// <summary>Клик во время движения: остановиться на клетке, в которую герой сейчас входит.</summary>
        public void RequestStop()
        {
            if (_session.State.IsMoving)
                _session.Execute(new StopHeroCommand());
        }

        public void Dispose() => _subscription?.Dispose();

        private void OnHeroStepped(HeroStepped stepped)
        {
            _hero.BeginStep(stepped.From, stepped.To);
            _camera.Follow(_layout.CellToWorld(stepped.To));
        }
    }
}
