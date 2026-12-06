using _Project.Develop.Runtime.App.WorldMap.CameraControl;
using _Project.Develop.Runtime.App.WorldMap.Input;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>
    /// Единый кадр карты в явном порядке: мышь → камера (дальше добавятся ввод по клеткам и движение героя).
    /// Работает только после WorldMapBootstrap.Run().
    /// </summary>
    public sealed class WorldMapLoop : ITickable
    {
        private readonly MapPointer _pointer;
        private readonly StrategyCameraController _camera;

        private bool _isRunning;

        public WorldMapLoop(MapPointer pointer, StrategyCameraController camera)
        {
            _pointer = pointer;
            _camera = camera;
        }

        public void Begin() => _isRunning = true;

        public void Tick()
        {
            if (!_isRunning)
                return;

            float deltaTime = Time.deltaTime;
            _pointer.Update();
            _camera.Tick(deltaTime);
        }
    }
}
