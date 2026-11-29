using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Player
{
    /// <summary>Death, respawn and invulnerability for the player.</summary>
    public sealed class PlayerLifecycle : MonoBehaviour
    {
        [SerializeField] private PlayerData data;
        [SerializeField] private Health health;
        [SerializeField] private PlayerController controller;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private BlinkEffect blink;
        [SerializeField] private AnimatorCharacterView view;
        [SerializeField] private VoidEventChannel playerDied, playerRespawned;
        [SerializeField] private AudioCueEventChannel sfx;
        [SerializeField] private AudioCue deathCue;
        [SerializeField] private FloatEventChannel hitStop;

        public bool IsAlive { get; private set; } = true;

        private void Awake()
        {
            if (health == null) health = GetComponent<Health>();
            if (controller == null) controller = GetComponent<PlayerController>();
            if (combat == null) combat = GetComponent<PlayerCombat>();
            if (blink == null) blink = GetComponent<BlinkEffect>();
            if (view == null) view = GetComponent<AnimatorCharacterView>();
            health.Configure(1f, Team.Player);
            ServiceRegistry.Register(this);
        }

        private void OnEnable() { if (health != null) health.Died += OnDied; }
        private void OnDisable() { if (health != null) health.Died -= OnDied; }
        private void OnDestroy() => ServiceRegistry.Unregister(this);

        private void OnDied(DamageInfo info)
        {
            if (!IsAlive) return;
            IsAlive = false;
            controller.SetControlEnabled(false);
            gameObject.layer = Layers.Body;
            if (view != null) view.PlayDeath(0);
            if (hitStop != null) hitStop.Raise(0.1f);
            if (sfx != null) sfx.Play(deathCue, transform.position);
            if (playerDied != null) playerDied.Raise();
        }

        public void Respawn(Vector2 position)
        {
            IsAlive = true;
            gameObject.layer = Layers.Player;
            controller.Teleport(position);
            if (combat != null && combat.Loadout != null) combat.Loadout.ResetForRespawn();
            health.Model.Reset();
            health.Model.SetInvulnerable(data.RespawnInvulnerability);
            if (view != null) view.ResetView();
            if (blink != null) blink.Blink(data.RespawnInvulnerability);
            controller.SetControlEnabled(true);
            controller.BeginWalkIn(data.WalkInDuration);
            if (playerRespawned != null) playerRespawned.Raise();
        }
    }
}
