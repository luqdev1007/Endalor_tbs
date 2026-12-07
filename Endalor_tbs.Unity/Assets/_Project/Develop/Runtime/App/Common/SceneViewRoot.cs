using UnityEngine;

namespace _Project.Develop.Runtime.App.Common
{
    /// <summary>
    /// Корень для объектов вида, создаваемых кодом: дочерние объекты скоупа живут и выгружаются вместе со сценой.
    /// </summary>
    public sealed class SceneViewRoot
    {
        public SceneViewRoot(Transform root)
        {
            Root = root;
        }

        public Transform Root { get; }

        public Transform CreateChild(string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(Root, false);
            return child;
        }
    }
}
