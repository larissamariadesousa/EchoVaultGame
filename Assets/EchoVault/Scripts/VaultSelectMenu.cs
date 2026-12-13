// ECHO VAULT - the Vault Select panel in the MainMenu scene.
// Put this on the VaultSelectPanel. Drag the 6 vault buttons and their texts into the lists,
// and set each button's OnClick to VaultSelectMenu -> PlayVault with its number (1 to 6).
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

namespace EchoVault
{
    public class VaultSelectMenu : MonoBehaviour
    {
        [SerializeField] string gameScene = "Game";
        [SerializeField] Button[] vaultButtons;
        [SerializeField] TMP_Text[] vaultLabels;
        [SerializeField] TMP_Text totalStarsText;
        [Tooltip("Names shown on locked cards after the last real vault (04, 05, 06...)")]
        [SerializeField] string[] lockedNames = { "GREENHOUSE", "THE RELAY", "CORE ACCESS" };

        void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            int total = 0;
            for (int i = 0; i < vaultButtons.Length; i++)
            {
                bool exists = i < VaultLibrary.Count;
                bool open = exists && VaultProgress.IsUnlocked(i);
                if (vaultButtons[i] != null) vaultButtons[i].interactable = open;
                if (i >= vaultLabels.Length || vaultLabels[i] == null) continue;

                if (!exists)
                {
                    int k = i - VaultLibrary.Count;
                    string future = k < lockedNames.Length ? lockedNames[k] : "";
                    vaultLabels[i].text = "VAULT " + (i + 1).ToString("00") + "\n" + future + "\nLOCKED";
                    continue;
                }
                VaultData v = VaultLibrary.Vaults[i];
                int stars = VaultProgress.Stars(i);
                total += stars;
                vaultLabels[i].text = open
                    ? "VAULT " + v.Number.ToString("00") + "\n" + v.Name + "\nSTARS " + stars + "/3" + (VaultProgress.IsCleared(i) ? "" : "  NEW")
                    : "VAULT " + v.Number.ToString("00") + "\n" + v.Name + "\nLOCKED";
            }
            if (totalStarsText != null) totalStarsText.text = "STARS " + total + " / " + (VaultLibrary.Count * 3);
        }

        /// <summary>Hook each vault button here with its number (1 to 6).</summary>
        public void PlayVault(int number)
        {
            int index = number - 1;
            if (index < 0 || index >= VaultLibrary.Count || !VaultProgress.IsUnlocked(index)) return;
            VaultProgress.CurrentIndex = index;
            VaultProgress.ChosenFromMenu = true;
            SceneManager.LoadScene(gameScene);
        }

        /// <summary>Optional "Reset progress" button (handy when testing).</summary>
        public void ResetProgress()
        {
            VaultProgress.ResetAll();
            Refresh();
        }
    }
}
