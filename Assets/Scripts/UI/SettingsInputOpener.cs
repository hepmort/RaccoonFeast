using System.Collections.Generic;
using UnityEngine;

namespace RaccoonFeast
{
    public class SettingsInputOpener : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SettingsMenu settingsMenu;

        [Header("Round State")]
        [SerializeField] private bool openOnlyWhileRoundIsPlaying = true;

        [Header("Behaviour")]
        [SerializeField] private bool toggleWithPauseInput = true;
        [SerializeField] private bool closeSettingsWithPauseInput = true;
        [SerializeField] private float inputCooldown = 0.25f;

        [Header("Player Search")]
        [SerializeField] private bool autoFindPlayers = true;
        [SerializeField] private float refreshPlayersInterval = 0.35f;

        [Header("Debug")]
        [SerializeField] private bool debugLogs = false;

        private readonly List<PlayerInputReader> subscribedReaders = new List<PlayerInputReader>();

        private float nextRefreshTime;
        private float lastInputTime = -999f;

        private void Awake()
        {
            if (settingsMenu == null)
                settingsMenu = FindObjectOfType<SettingsMenu>(true);
        }

        private void OnEnable()
        {
            RefreshPlayers();
        }

        private void OnDisable()
        {
            UnsubscribeAll();
        }

        private void Update()
        {
            if (!autoFindPlayers)
                return;

            if (Time.unscaledTime < nextRefreshTime)
                return;

            nextRefreshTime = Time.unscaledTime + refreshPlayersInterval;
            RefreshPlayers();
        }

        private void RefreshPlayers()
        {
            PlayerInputReader[] readers = FindObjectsOfType<PlayerInputReader>(true);

            for (int i = subscribedReaders.Count - 1; i >= 0; i--)
            {
                if (subscribedReaders[i] == null)
                    subscribedReaders.RemoveAt(i);
            }

            for (int i = 0; i < readers.Length; i++)
            {
                PlayerInputReader reader = readers[i];

                if (reader == null)
                    continue;

                if (subscribedReaders.Contains(reader))
                    continue;

                reader.OnPausePressed += HandlePausePressed;
                subscribedReaders.Add(reader);

                if (debugLogs)
                    Debug.Log($"[SettingsInputOpener] Subscribed to {reader.name}", reader);
            }
        }

        private void UnsubscribeAll()
        {
            for (int i = 0; i < subscribedReaders.Count; i++)
            {
                if (subscribedReaders[i] != null)
                    subscribedReaders[i].OnPausePressed -= HandlePausePressed;
            }

            subscribedReaders.Clear();
        }

        private void HandlePausePressed()
        {
            if (!toggleWithPauseInput)
                return;

            if (ConfirmationPopup.AnyOpen)
                return;

            if (openOnlyWhileRoundIsPlaying)
            {
                if (RoundManager.Instance == null || !RoundManager.Instance.IsPlaying)
                    return;
            }

            if (Time.unscaledTime < lastInputTime + inputCooldown)
                return;

            lastInputTime = Time.unscaledTime;

            if (settingsMenu == null)
                settingsMenu = FindObjectOfType<SettingsMenu>(true);

            if (settingsMenu == null)
            {
                Debug.LogWarning("[SettingsInputOpener] No SettingsMenu found.", this);
                return;
            }

            if (settingsMenu.IsOpen)
            {
                if (closeSettingsWithPauseInput)
                    settingsMenu.Close();

                return;
            }

            settingsMenu.OpenFromPlayerManager();
        }
    }
}