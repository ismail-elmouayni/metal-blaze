using System;

namespace MetalSlugX.Core
{
    public interface ISceneLoader
    {
        bool IsLoading { get; }
        void Load(string sceneName, Action onLoaded = null);
    }
}
