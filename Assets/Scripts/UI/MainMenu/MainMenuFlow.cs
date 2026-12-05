using System;
using UnityEngine;

namespace LoseJack.UI
{
    /// <summary>
    /// Connects the main menu scene's screens. SETTINGS opens the settings screen and BACK / CONFIRM close it,
    /// both under the card transition. NEW plays the card transition and loads the game scene behind it.
    /// On start, the menu opens under the transition: its entrance starts as the wipe reveals it.
    /// </summary>
    public class MainMenuFlow : MonoBehaviour
    {
        [SerializeField] private MainMenuScreen menu;
        [SerializeField] private SettingsScreen settings;

        [Tooltip("Scene NEW loads behind the card transition. It must be in Build Settings. Empty: NEW only plays the transition.")]
        [SerializeField] private string gameScene;

        private void OnEnable()
        {
            if (!menu || !settings)
            {
                Debug.LogError("MainMenuFlow: assign the menu and the settings screen.", this);
                return;
            }
            menu.SettingsClicked += OpenSettings;
            menu.NewGameClicked += StartGame;
            settings.CloseClicked += CloseSettings;
        }

        // In Start (after every OnEnable, before the first frame), so the screen is black from the first frame.
        private void Start()
        {
            if (!menu) return;
            if (TransitionScreen.Instance) TransitionScreen.Instance.Reveal(menu.PlayEntrance);
            else menu.PlayEntrance();
        }

        private void OnDisable()
        {
            if (!menu || !settings) return;
            menu.SettingsClicked -= OpenSettings;
            menu.NewGameClicked -= StartGame;
            settings.CloseClicked -= CloseSettings;
        }

        // Settings starts its entrance as the wipe leaves (left-to-right).
        private void OpenSettings() => Swap(null, settings.Open, reverse: false);

        // Settings hides at once under the wipe, and the menu replays its entrance as the wipe sweeps back (right-to-left).
        private void CloseSettings(bool keep) => Swap(() => settings.Close(keep, instant: true), menu.PlayEntrance, reverse: true);

        private void StartGame()
        {
            if (TransitionScreen.Instance) TransitionScreen.Instance.Play(gameScene);
            else Debug.LogError("MainMenuFlow: there is no TransitionScreen, so NEW does nothing.", this);
        }

        // Without a TransitionScreen, or if it can't play (busy), the screens still swap instantly.
        private static void Swap(Action covered, Action revealing, bool reverse)
        {
            if (TransitionScreen.Instance && TransitionScreen.Instance.Play(covered, revealing, reverse)) return;
            covered?.Invoke();
            revealing?.Invoke();
        }
    }
}
