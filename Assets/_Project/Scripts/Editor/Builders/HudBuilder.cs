using MetalSlugX.Core;
using MetalSlugX.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MetalSlugX.EditorTools.BuilderUtil;
using static MetalSlugX.EditorTools.PrefabKit;

namespace MetalSlugX.EditorTools
{
    /// <summary>Builds UI/HUD.prefab (score, lives, grenades, ammo, credits, prisoner icons, GO arrow).</summary>
    public static class HudBuilder
    {
        public static void Run()
        {
            var canvas = UiKit.Canvas("HUD", 10);
            var tl = new Vector2(0f, 1f);
            var tr = new Vector2(1f, 1f);
            var bl = new Vector2(0f, 0f);

            var score = UiKit.Text(canvas, "Score", "0", 16, TextAlignmentOptions.TopLeft, tl, new Vector2(8, -6), new Vector2(160, 24));
            var lives = UiKit.Text(canvas, "Lives", "3", 14, TextAlignmentOptions.TopLeft, tl, new Vector2(8, -28), new Vector2(60, 20));
            var credits = UiKit.Text(canvas, "Credits", "03", 12, TextAlignmentOptions.TopRight, tr, new Vector2(-8, -6), new Vector2(80, 20));
            var ammo = UiKit.Text(canvas, "Ammo", "inf", 14, TextAlignmentOptions.BottomLeft, bl, new Vector2(8, 8), new Vector2(90, 20));
            var grenades = UiKit.Text(canvas, "Grenades", "10", 14, TextAlignmentOptions.BottomLeft, bl, new Vector2(110, 8), new Vector2(60, 20));

            var icons = new Image[5];
            for (int i = 0; i < icons.Length; i++)
            {
                var rt = UiKit.Rect(canvas, "Prisoner" + (i + 1));
                UiKit.Anchor(rt, tr, tr, new Vector2(-8 - i * 14, -30), new Vector2(12, 12));
                icons[i] = rt.gameObject.AddComponent<Image>();
                icons[i].color = new Color(1f, 0.85f, 0.3f);
                icons[i].enabled = false;
                icons[i].raycastTarget = false;
            }

            var arrow = UiKit.Text(canvas, "GoArrow", "GO >>", 20, TextAlignmentOptions.Center, new Vector2(0.9f, 0.5f), Vector2.zero, new Vector2(100, 30));
            arrow.color = new Color(1f, 0.9f, 0.2f);
            arrow.gameObject.SetActive(false);

            var hud = canvas.AddComponent<HudView>();
            SetRef(hud, "scoreChanged", Ev<IntEventChannel>("ScoreChanged"));
            SetRef(hud, "livesChanged", Ev<IntEventChannel>("LivesChanged"));
            SetRef(hud, "grenadesChanged", Ev<IntEventChannel>("GrenadesChanged"));
            SetRef(hud, "prisonersChanged", Ev<IntEventChannel>("PrisonersChanged"));
            SetRef(hud, "creditsChanged", Ev<IntEventChannel>("CreditsChanged"));
            SetRef(hud, "ammoChanged", Ev<AmmoEventChannel>("AmmoChanged"));
            SetRef(hud, "scoreText", score);
            SetRef(hud, "livesText", lives);
            SetRef(hud, "grenadesText", grenades);
            SetRef(hud, "ammoText", ammo);
            SetRef(hud, "creditsText", credits);
            SetRefArray(hud, "prisonerIcons", icons);

            var go = canvas.AddComponent<GoArrowView>();
            SetRef(go, "encounterCleared", Ev<VoidEventChannel>("EncounterCleared"));
            SetRef(go, "encounterLocked", Ev<VoidEventChannel>("EncounterLocked"));
            SetRef(go, "arrow", arrow.gameObject);

            Save(canvas, "UI/HUD");
        }
    }
}
