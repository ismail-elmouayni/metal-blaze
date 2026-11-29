using MetalSlugX.Audio;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Pickups
{
    [CreateAssetMenu(menuName = "MetalSlugX/Pickups/Pickup Data")]
    public sealed class PickupData : ScriptableObject
    {
        [SerializeField] private PickupKind kind = PickupKind.Score;
        [SerializeField] private string displayName;
        [SerializeField] private Sprite sprite;
        [SerializeField] private WeaponData weapon;
        [SerializeField, Min(0)] private int amount;
        [SerializeField, Min(0)] private int points;
        [SerializeField] private AudioCue cue;
        [SerializeField] private AudioCue announcerCue;

        public PickupKind Kind => kind;
        public string DisplayName => displayName;
        public Sprite Sprite => sprite;
        public WeaponData Weapon => weapon;
        public int Amount => amount;
        public int Points => points;
        public AudioCue Cue => cue;
        public AudioCue AnnouncerCue => announcerCue;
    }
}
