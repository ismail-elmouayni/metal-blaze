using MetalSlugX.Audio;
using UnityEngine;

namespace MetalSlugX.Level
{
    [CreateAssetMenu(menuName = "MetalSlugX/Level/Mission Data")]
    public sealed class MissionData : ScriptableObject
    {
        [SerializeField] private string displayName = "MISSION 1 - MEDINA";
        [SerializeField] private string sceneName = "Stage1_Medina";
        [SerializeField] private float stageMinX = 0f;
        [SerializeField] private float stageMaxX = 380f;
        [SerializeField] private AudioCue music;
        [SerializeField] private AudioCue bossMusic;

        public string DisplayName => displayName;
        public string SceneName => sceneName;
        public float StageMinX => stageMinX;
        public float StageMaxX => stageMaxX;
        public AudioCue Music => music;
        public AudioCue BossMusic => bossMusic;
    }
}
