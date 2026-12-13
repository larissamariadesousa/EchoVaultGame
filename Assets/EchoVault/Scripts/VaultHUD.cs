// ECHO VAULT - HUD, toast messages and the Pause / Win / Game Over panels.
// Put this on the Canvas of the Game scene and drag the UI objects into its fields.
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace EchoVault
{
    public class VaultHUD : MonoBehaviour
    {
        // Palette from the style guide
        public static readonly Color Mint = new Color32(108, 242, 194, 255);
        public static readonly Color Amber = new Color32(255, 207, 90, 255);
        public static readonly Color Red = new Color32(255, 79, 94, 255);
        public static readonly Color Blue = new Color32(79, 195, 255, 255);
        public static readonly Color Muted = new Color32(94, 107, 128, 255);

        [Header("Top bar")]
        [SerializeField] TMP_Text vaultNumberText;
        [SerializeField] TMP_Text vaultNameText;
        [SerializeField] Image batteryFill;
        [SerializeField] TMP_Text batteryText;
        [SerializeField] TMP_Text movesText;
        [SerializeField] TMP_Text echoText;

        [Header("Side panel")]
        [SerializeField] TMP_Text objectivesText;
        [SerializeField] TMP_Text hintText;

        [Header("Toast")]
        [SerializeField] CanvasGroup toastGroup;
        [SerializeField] Image toastBackground;
        [SerializeField] TMP_Text toastText;
        [SerializeField] float toastSeconds = 1.6f;

        [Header("Panels")]
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject winPanel;
        [Tooltip("Optional: the big title of the Win panel")]
        [SerializeField] TMP_Text winTitle;
        [Tooltip("Optional: the text inside the NEXT VAULT button")]
        [SerializeField] TMP_Text nextButtonLabel;
        [SerializeField] TMP_Text winStatsText;
        [SerializeField] Image[] winStars;
        [SerializeField] GameObject gameOverPanel;
        [SerializeField] TMP_Text gameOverTitle;
        [SerializeField] TMP_Text gameOverReason;
        [SerializeField] TMP_Text gameOverTip;

        float toastTimer;

        void Awake()
        {
            if (pausePanel != null) pausePanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (toastGroup != null) toastGroup.alpha = 0f;
        }

        void Update()
        {
            if (toastGroup == null || toastTimer <= 0f) return;
            toastTimer -= Time.unscaledDeltaTime;
            toastGroup.alpha = Mathf.Clamp01(toastTimer / 0.3f);   // fades out in the last 0.3 s
        }

        public void SetVault(int number, string vaultName)
        {
            if (vaultNumberText != null) vaultNumberText.text = "VAULT " + number.ToString("00");
            if (vaultNameText != null) vaultNameText.text = vaultName;
        }

        public void SetBattery(int value, int max)
        {
            Color c = value <= 5 ? Red : value <= 10 ? Amber : Mint;
            if (batteryFill != null)
            {
                batteryFill.fillAmount = Mathf.Clamp01((float)value / max);
                batteryFill.color = c;
            }
            if (batteryText != null)
            {
                batteryText.text = value + " / " + max;
                batteryText.color = c;
            }
        }

        public void SetMoves(int moves, int par)
        {
            if (movesText != null) movesText.text = "MOVES " + moves + "  (PAR " + par + ")";
        }

        public void SetEcho(bool deployed)
        {
            if (echoText == null) return;
            echoText.text = deployed ? "ECHO: DEPLOYED" : "ECHO: READY";
            echoText.color = deployed ? Amber : Mint;
        }

        /// <summary>First objective changes per vault (null hides it). The chip line only shows if the vault has a chip.</summary>
        public void SetObjectives(string first, bool firstDone, bool reachedExit, bool hasChip, bool gotChip)
        {
            if (objectivesText == null) return;
            string text = "";
            if (!string.IsNullOrEmpty(first)) text += Objective(firstDone, first) + "\n";
            text += Objective(reachedExit, "Reach the exit hatch");
            if (hasChip) text += "\n" + Objective(gotChip, "Bonus: Data Chip (risky)");
            objectivesText.text = text;
        }

        static string Objective(bool done, string label)
        {
            return done
                ? "<color=#6CF2C2>[X]</color> <color=#9AA9BD><s>" + label + "</s></color>"
                : "<color=#5E6B80>[ ]</color> " + label;
        }

        public void SetHint(string hint)
        {
            if (hintText != null) hintText.text = hint;
        }

        public void Toast(string message, Color color)
        {
            if (toastGroup == null || toastText == null) return;
            toastText.text = message;
            if (toastBackground != null) toastBackground.color = color;
            toastGroup.alpha = 1f;
            toastTimer = toastSeconds;
        }

        public void ShowPause(bool show)
        {
            if (pausePanel != null) pausePanel.SetActive(show);
        }

        /// <summary>stars = { escaped, par star, chip star } (par and chip stars are kept from earlier attempts).</summary>
        public void ShowWin(int moves, int par, int battery, int maxBattery, int chips, int chipTotal, bool[] stars, bool lastVault)
        {
            if (winPanel == null) return;
            winPanel.SetActive(true);

            for (int i = 0; i < winStars.Length && i < stars.Length; i++)
                if (winStars[i] != null) winStars[i].color = stars[i] ? Amber : Muted;

            if (winTitle != null) winTitle.text = lastVault ? "ALL VAULTS CLEARED" : "VAULT CLEARED";
            if (nextButtonLabel != null) nextButtonLabel.text = lastVault ? "FINISH" : "NEXT VAULT";

            if (winStatsText != null)
                winStatsText.text =
                    "MOVES  " + moves + "   (PAR " + par + ")\n" +
                    "BATTERY LEFT  " + battery + " / " + maxBattery + "\n" +
                    (chipTotal > 0 ? "DATA CHIP  " + chips + " / " + chipTotal : "NO DATA CHIP IN THIS VAULT");
        }

        public void ShowGameOver(string title, string reason, string tip)
        {
            if (gameOverPanel == null) return;
            gameOverPanel.SetActive(true);
            if (gameOverTitle != null) gameOverTitle.text = title;
            if (gameOverReason != null) gameOverReason.text = reason;
            if (gameOverTip != null) gameOverTip.text = "TIP: " + tip;
        }
    }
}
