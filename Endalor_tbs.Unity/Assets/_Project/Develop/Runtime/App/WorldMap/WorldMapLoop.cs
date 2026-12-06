using _Project.Develop.Runtime.App.WorldMap.CameraControl;
using _Project.Develop.Runtime.App.WorldMap.Hero;
using _Project.Develop.Runtime.App.WorldMap.Input;
using _Project.Develop.Runtime.App.WorldMap.Route;
using UnityEngine;
using VContainer.Unity;

namespace _Project.Develop.Runtime.App.WorldMap
{
    /// <summary>
    /// Единый кадр карты в явном порядке: мышь → клики по клеткам → движение героя → камера → подписи.
    /// Работает только после WorldMapBootstrap.Run().
    /// </summary>
    public sealed class WorldMapLoop : ITickable
    {
        private readonly MapPointer _pointer;
        private readonly StrategyCameraController _camera;
        private readonly MapInputController _input;
        private readonly HeroMovementDriver _driver;
        private readonly RoutePreviewView _routePreview;

        private bool _isRunning;

        public WorldMapLoop(MapPointer pointer, StrategyCameraController camera, MapInputController input,
            HeroMovementDriver driver, RoutePreviewView routePreview)
        {
            _pointer = pointer;
            _camera = camera;
            _input = input;
            _driver = driver;
            _routePreview = routePreview;
        }

        public void Begin() => _isRunning = true;

        public void Tick()
        {
            if (!_isRunning)
                return;

            float deltaTime = Time.deltaTime;
            _pointer.Update();
            _input.Tick();
            _driver.Tick(deltaTime);
            _camera.Tick(deltaTime);
            _routePreview.UpdateLabel();
        }
    }
}
