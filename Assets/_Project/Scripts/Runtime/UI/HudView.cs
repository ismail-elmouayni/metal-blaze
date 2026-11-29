using MetalSlugX.Core;
using MetalSlugX.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetalSlugX.UI
{
    /// <summary>In-stage HUD: score, lives, grenades, ammo, prisoner icons, credits. Updates synchronously on channel events.</summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private IntEventChannel scoreChanged, livesChanged, grenadesChanged, prisonersChanged, creditsChanged;
        [SerializeField] private AmmoEventChannel ammoChanged;
        [SerializeField] private TMP_Text scoreText, livesText, grenadesText, ammoText, creditsText;
        [SerializeField] private Image[] prisonerIcons = System.Array.Empty<Image>();

        private void OnEnable()
        {
            if (scoreChanged != null) scoreChanged.Raised += SetScore;
            if (livesChanged != null) livesChanged.Raised += SetLives;
            if (grenadesChanged != null) grenadesChanged.Raised += SetGrenades;
            if (prisonersChanged != null) prisonersChanged.Raised += SetPrisoners;
            if (creditsChanged != null) creditsChanged.Raised += SetCredits;
            if (ammoChanged != null) ammoChanged.Raised += SetAmmo;
        }

        private void OnDisable()
        {
            if (scoreChanged != null) scoreChanged.Raised -= SetScore;
            if (livesChanged != null) livesChanged.Raised -= SetLives;
            if (grenadesChanged != null) grenadesChanged.Raised -= SetGrenades;
            if (prisonersChanged != null) prisonersChanged.Raised -= SetPrisoners;
            if (creditsChanged != null) creditsChanged.Raised -= SetCredits;
            if (ammoChanged != null) ammoChanged.Raised -= SetAmmo;
        }

        private void Start()
        {
            if (!ServiceRegistry.TryGet<IGameSession>(out var s)) return;
            SetScore(s.Score);
            SetLives(s.Lives);
            SetCredits(s.Credits);
            SetPrisoners(s.PrisonersRescued);
        }

        // Values change rarely (not per frame), so plain string conversion is fine and keeps TMP.text readable.
        private void SetScore(int v) { if (scoreText != null) scoreText.text = v.ToString(); }
        private void SetLives(int v) { if (livesText != null) livesText.text = v.ToString(); }
        private void SetGrenades(int v) { if (grenadesText != null) grenadesText.text = v.ToString(); }
        private void SetCredits(int v) { if (creditsText != null) creditsText.text = v.ToString("00"); }

        private void SetAmmo(AmmoState a)
        {
            if (ammoText != null) ammoText.text = a.Infinite ? "inf" : a.Ammo.ToString();
        }

        private void SetPrisoners(int count)
        {
            for (int i = 0; i < prisonerIcons.Length; i++)
                if (prisonerIcons[i] != null) prisonerIcons[i].enabled = i < count;
        }
    }
}
