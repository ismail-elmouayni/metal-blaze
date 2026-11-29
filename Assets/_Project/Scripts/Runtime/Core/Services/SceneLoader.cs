using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MetalSlugX.Core
{
    public sealed class SceneLoader : MonoBehaviour, ISceneLoader
    {
        private Action _onLoaded;

        public bool IsLoading { get; private set; }

        public void Load(string sceneName, Action onLoaded = null)
        {
            if (IsLoading) return;
            IsLoading = true;
            _onLoaded = onLoaded;
            var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                IsLoading = false;
                Debug.LogError($"SceneLoader: cannot load scene '{sceneName}' (not in build settings?).", this);
                return;
            }
            op.completed += OnCompleted;
        }

        private void OnCompleted(AsyncOperation op)
        {
            IsLoading = false;
            var cb = _onLoaded;
            _onLoaded = null;
            cb?.Invoke();
        }
    }
}
