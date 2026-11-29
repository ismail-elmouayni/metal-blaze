using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.UI
{
    /// <summary>Spawns pooled score popups on kills, score awards and prisoner rescues.</summary>
    public sealed class ScorePopupSpawner : MonoBehaviour
    {
        [SerializeField] private ScorePopup popupPrefab;
        [SerializeField] private EnemyKilledEventChannel enemyKilled;
        [SerializeField] private ScoreAwardEventChannel scoreAward;
        [SerializeField] private PrisonerRescuedEventChannel prisonerRescued;

        private IPoolService _pool;

        private void OnEnable()
        {
            if (enemyKilled != null) enemyKilled.Raised += OnKilled;
            if (scoreAward != null) scoreAward.Raised += OnAward;
            if (prisonerRescued != null) prisonerRescued.Raised += OnRescued;
        }

        private void OnDisable()
        {
            if (enemyKilled != null) enemyKilled.Raised -= OnKilled;
            if (scoreAward != null) scoreAward.Raised -= OnAward;
            if (prisonerRescued != null) prisonerRescued.Raised -= OnRescued;
        }

        private void Start() => ServiceRegistry.TryGet(out _pool);

        private void OnKilled(EnemyKilledEvent e) { if (e.AwardScore) Spawn(e.Position, e.Score.ToString()); }
        private void OnAward(ScoreAward a) => Spawn(a.Position, a.Points.ToString());
        private void OnRescued(PrisonerRescuedEvent e) => Spawn(e.Position, e.DisplayName + " " + e.Points);

        private void Spawn(Vector2 pos, string text)
        {
            if (_pool == null || popupPrefab == null) return;
            var p = _pool.Spawn(popupPrefab, pos + Vector2.up * 1f, Quaternion.identity);
            p.Show(text);
        }
    }
}
