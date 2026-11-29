using MetalSlugX.Audio;
using UnityEngine;

namespace MetalSlugX.Game
{
    [CreateAssetMenu(menuName = "MetalSlugX/Game/Game Rules")]
    public sealed class GameRules : ScriptableObject
    {
        [SerializeField, Min(1)] private int startLives = 3;
        [SerializeField, Min(0)] private int continues = 3;
        [SerializeField, Min(1f)] private float continueSeconds = 10f;
        [SerializeField, Min(1)] private int maxLiveEnemies = 8;
        [SerializeField, Min(0f)] private float minSpawnDistance = 3f;
        [SerializeField, Min(0f)] private float offscreenMargin = 1f;
        [SerializeField, Min(0f)] private float missionBanner = 2.5f;
        [SerializeField, Min(0f)] private float goBanner = 0.8f;
        [SerializeField, Min(0f)] private float bossDefeatFreeze = 1.5f;
        [SerializeField, Min(0f)] private float missionCompleteBanner = 2f;
        [SerializeField, Min(0f)] private float tallyLineInterval = 0.6f;
        [SerializeField, Min(1)] private int highScoreCapacity = 5;
        [SerializeField, Min(0f)] private float highScoreShowSeconds = 6f;
        [SerializeField, Range(0f, 1f)] private float pauseDuck = 0.3f;
        [SerializeField, Min(0f)] private float gameOverSeconds = 3f;
        [SerializeField, Min(0f)] private float playerDownSeconds = 1.2f;
        [SerializeField] private string titleSceneName = "Title";
        [SerializeField] private AudioCue titleMusic;
        [SerializeField] private AudioCue resultsMusic;

        public int StartLives => startLives;
        public int Continues => continues;
        public float ContinueSeconds => continueSeconds;
        public int MaxLiveEnemies => maxLiveEnemies;
        public float MinSpawnDistance => minSpawnDistance;
        public float OffscreenMargin => offscreenMargin;
        public float MissionBanner => missionBanner;
        public float GoBanner => goBanner;
        public float BossDefeatFreeze => bossDefeatFreeze;
        public float MissionCompleteBanner => missionCompleteBanner;
        public float TallyLineInterval => tallyLineInterval;
        public int HighScoreCapacity => highScoreCapacity;
        public float HighScoreShowSeconds => highScoreShowSeconds;
        public float PauseDuck => pauseDuck;
        public float GameOverSeconds => gameOverSeconds;
        public float PlayerDownSeconds => playerDownSeconds;
        public string TitleSceneName => titleSceneName;
        public AudioCue TitleMusic => titleMusic;
        public AudioCue ResultsMusic => resultsMusic;
    }
}
