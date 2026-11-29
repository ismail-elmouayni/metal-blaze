using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    public sealed class GrenadeThrower : MonoBehaviour
    {
        [SerializeField] private Transform throwOrigin;
        [SerializeField] private AudioCueEventChannel sfx;

        private IProjectileFactory _factory;

        public void Throw(ThrowableData data, int facing, Team team)
        {
            if (_factory == null && !ServiceRegistry.TryGet(out _factory)) return;
            float a = data.ThrowAngleDeg * Mathf.Deg2Rad;
            var velocity = new Vector2(Mathf.Cos(a) * facing, Mathf.Sin(a)) * data.ThrowSpeed;
            Vector2 origin = throwOrigin != null ? (Vector2)throwOrigin.position : (Vector2)transform.position;
            _factory.Lob(data.Projectile, origin, velocity, team, gameObject);
            if (sfx != null) sfx.Play(data.ThrowCue, origin);
        }
    }
}
