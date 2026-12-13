// ECHO VAULT - which vault is being played, and what the player has unlocked and earned.
// Saved with PlayerPrefs, so progress stays after closing the game.
using UnityEngine;

namespace EchoVault
{
    public static class VaultProgress
    {
        const string Prefix = "echovault_";

        /// <summary>Index (0-based) of the vault the Game scene should load.</summary>
        public static int CurrentIndex;

        /// <summary>True when the menu picked the vault (otherwise VaultGame may use its test vault).</summary>
        public static bool ChosenFromMenu;

        public static int UnlockedCount
        {
            get { return Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "unlocked", 1), 1, VaultLibrary.Count); }
        }

        public static bool IsUnlocked(int index) { return index < UnlockedCount; }
        public static bool IsCleared(int index) { return PlayerPrefs.GetInt(Prefix + index + "_cleared", 0) == 1; }
        public static bool HasParStar(int index) { return PlayerPrefs.GetInt(Prefix + index + "_par", 0) == 1; }
        public static bool HasChipStar(int index) { return PlayerPrefs.GetInt(Prefix + index + "_chip", 0) == 1; }

        /// <summary>Stars are kept across attempts: escape + par run + chip run.</summary>
        public static int Stars(int index)
        {
            return (IsCleared(index) ? 1 : 0) + (HasParStar(index) ? 1 : 0) + (HasChipStar(index) ? 1 : 0);
        }

        public static void RecordWin(int index, bool atPar, bool gotChip)
        {
            PlayerPrefs.SetInt(Prefix + index + "_cleared", 1);
            if (atPar) PlayerPrefs.SetInt(Prefix + index + "_par", 1);
            if (gotChip) PlayerPrefs.SetInt(Prefix + index + "_chip", 1);
            if (index + 1 >= UnlockedCount) PlayerPrefs.SetInt(Prefix + "unlocked", index + 2);
            PlayerPrefs.Save();
        }

        /// <summary>The first vault not cleared yet (or the last one when everything is cleared).</summary>
        public static int FirstUnfinished()
        {
            for (int i = 0; i < VaultLibrary.Count; i++)
                if (!IsCleared(i)) return i;
            return VaultLibrary.Count - 1;
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(Prefix + "unlocked");
            for (int i = 0; i < VaultLibrary.Count; i++)
            {
                PlayerPrefs.DeleteKey(Prefix + i + "_cleared");
                PlayerPrefs.DeleteKey(Prefix + i + "_par");
                PlayerPrefs.DeleteKey(Prefix + i + "_chip");
            }
            PlayerPrefs.Save();
        }
    }
}
