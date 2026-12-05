using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>Connects the main menu scene's screens: SETTINGS opens the settings screen.</summary>
    public class MainMenuFlow : MonoBehaviour
    {
        [SerializeField] private MainMenuScreen menu;
        [SerializeField] private SettingsScreen settings;

        private void OnEnable()
        {
            if (menu && settings) menu.SettingsClicked += settings.Open;
            else Debug.LogError("MainMenuFlow: assign the menu and the settings screen.", this);
        }

        private void OnDisable()
        {
            if (menu && settings) menu.SettingsClicked -= settings.Open;
        }
    }
}
