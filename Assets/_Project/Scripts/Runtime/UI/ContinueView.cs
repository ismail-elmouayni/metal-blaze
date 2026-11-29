using TMPro;
using UnityEngine;

namespace MetalSlugX.UI
{
    public sealed class ContinueView : MonoBehaviour
    {
        [SerializeField] private TMP_Text countdownText;
        [SerializeField] private TMP_Text creditsText;

        public void Show(int seconds, int credits)
        {
            gameObject.SetActive(true);
            if (countdownText != null) countdownText.text = "CONTINUE? " + seconds;
            if (creditsText != null) creditsText.text = "CREDITS " + credits.ToString("00");
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
