using UnityEngine;

namespace WarThunderClone
{
    internal abstract class Singleton<T> : MonoBehaviour where T : Singleton<T>
    {
        internal static T Instance { get; private set; }

        protected virtual void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = (T)this;
        }

        protected virtual void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}