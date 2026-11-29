using System;
using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Level
{
    /// <summary>Lantern checkpoint: a trigger on layer LevelTrigger that reports once when the player touches it.</summary>
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] private int index;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private SpriteRenderer lantern;
        [SerializeField] private Color litColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private AudioCueEventChannel sfx;
        [SerializeField] private AudioCue cue;

        private bool _reached;

        public int Index => index;
        public Vector2 SpawnPosition => spawnPoint != null ? (Vector2)spawnPoint.position : (Vector2)transform.position;
        public event Action<Checkpoint> Reached;

        public void Light()
        {
            if (lantern != null) lantern.color = litColor;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_reached || other.gameObject.layer != Layers.Player) return;
            _reached = true;
            Light();
            if (sfx != null) sfx.Play(cue, transform.position);
            Reached?.Invoke(this);
        }
    }
}
