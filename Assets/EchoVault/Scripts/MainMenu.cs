// ECHO VAULT - main menu buttons. Put this on the Canvas of the MainMenu scene.
// PLAY continues from the first vault not cleared yet.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoVault
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] string gameScene = "Game";
        [SerializeField] GameObject howToPlayPanel;
        [SerializeField] GameObject vaultSelectPanel;

        void Start()
        {
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (vaultSelectPanel != null) vaultSelectPanel.SetActive(false);
        }

        void Update()
        {
            bool howToOpen = howToPlayPanel != null && howToPlayPanel.activeSelf;
            bool selectOpen = vaultSelectPanel != null && vaultSelectPanel.activeSelf;

            if (VaultInput.Pause())
            {
                if (howToOpen) HideHowToPlay();
                if (selectOpen) HideVaultSelect();
            }
            else if (!howToOpen && !selectOpen && VaultInput.Confirm())
            {
                Play();
            }
        }

        public void Play()
        {
            VaultProgress.CurrentIndex = VaultProgress.FirstUnfinished();
            VaultProgress.ChosenFromMenu = true;
            SceneManager.LoadScene(gameScene);
        }

        public void ShowHowToPlay()
        {
            if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
        }

        public void HideHowToPlay()
        {
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
        }

        public void ShowVaultSelect()
        {
            if (vaultSelectPanel != null) vaultSelectPanel.SetActive(true);
        }

        public void HideVaultSelect()
        {
            if (vaultSelectPanel != null) vaultSelectPanel.SetActive(false);
        }

        public void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
