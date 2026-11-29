using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Game
{
    /// <summary>Connects gameplay event channels to the session and session events to HUD channels.</summary>
    public sealed class GameSessionBridge : MonoBehaviour
    {
        [SerializeField] private ScoringRules scoring;
        [SerializeField] private EnemyKilledEventChannel enemyKilled;
        [SerializeField] private ScoreAwardEventChannel scoreAward;
        [SerializeField] private PrisonerRescuedEventChannel prisonerRescued;
        [SerializeField] private VoidEventChannel playerShotFired, playerShotHit;
        [SerializeField] private IntEventChannel scoreChanged, livesChanged, creditsChanged, prisonersChanged;
        [SerializeField] private AudioCueEventChannel sfx;
        [SerializeField] private AudioCue oneUpCue;

        private IGameSession _session;

        private void OnEnable()
        {
            if (enemyKilled != null) enemyKilled.Raised += OnEnemyKilled;
            if (scoreAward != null) scoreAward.Raised += OnScoreAward;
            if (prisonerRescued != null) prisonerRescued.Raised += OnPrisonerRescued;
            if (playerShotFired != null) playerShotFired.Raised += OnShotFired;
            if (playerShotHit != null) playerShotHit.Raised += OnShotHit;
        }

        private void OnDisable()
        {
            if (enemyKilled != null) enemyKilled.Raised -= OnEnemyKilled;
            if (scoreAward != null) scoreAward.Raised -= OnScoreAward;
            if (prisonerRescued != null) prisonerRescued.Raised -= OnPrisonerRescued;
            if (playerShotFired != null) playerShotFired.Raised -= OnShotFired;
            if (playerShotHit != null) playerShotHit.Raised -= OnShotHit;
            if (_session != null)
            {
                _session.ScoreChanged -= OnScoreChanged;
                _session.LivesChanged -= OnLivesChanged;
                _session.CreditsChanged -= OnCreditsChanged;
                _session.PrisonersChanged -= OnPrisonersChanged;
                _session.ExtraLifeAwarded -= OnExtraLife;
            }
            _session = null;
        }

        private void Start() => Resolve();

        private bool Resolve()
        {
            if (_session != null) return true;
            if (!ServiceRegistry.TryGet(out _session)) return false;
            _session.ScoreChanged += OnScoreChanged;
            _session.LivesChanged += OnLivesChanged;
            _session.CreditsChanged += OnCreditsChanged;
            _session.PrisonersChanged += OnPrisonersChanged;
            _session.ExtraLifeAwarded += OnExtraLife;
            return true;
        }

        private void Update()
        {
            if (_session != null) _session.Tick(Time.deltaTime);
        }

        private void OnEnemyKilled(EnemyKilledEvent e)
        {
            if (!e.AwardScore || !Resolve()) return;
            int bonus = e.ByMelee && scoring != null ? scoring.KnifeBonus : 0;
            _session.AddScore(e.Score + bonus);
        }

        private void OnScoreAward(ScoreAward a) { if (Resolve()) _session.AddScore(a.Points); }

        private void OnPrisonerRescued(PrisonerRescuedEvent e)
        {
            if (!Resolve()) return;
            _session.RecordPrisoner();
            _session.AddScore(e.Points);
        }

        private void OnShotFired() { if (Resolve()) _session.RecordShot(); }
        private void OnShotHit() { if (Resolve()) _session.RecordHit(); }

        private void OnScoreChanged(int v) { if (scoreChanged != null) scoreChanged.Raise(v); }
        private void OnLivesChanged(int v) { if (livesChanged != null) livesChanged.Raise(v); }
        private void OnCreditsChanged(int v) { if (creditsChanged != null) creditsChanged.Raise(v); }
        private void OnPrisonersChanged(int v) { if (prisonersChanged != null) prisonersChanged.Raise(v); }
        private void OnExtraLife() { if (sfx != null) sfx.Play(oneUpCue, Vector2.zero); }
    }
}
