using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaccoonFeast
{
    public class NoiseUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private NoiseManager noiseManager;
        [SerializeField] private Slider noiseSlider;
        [SerializeField] private TMP_Text noiseText;

        [Header("Text")]
        [SerializeField] private string prefix = "Noise: ";

        private bool subscribed;

        private void Awake()
        {
            if (noiseManager == null)
                noiseManager = NoiseManager.Instance;
        }

        private void OnEnable()
        {
            TrySubscribe();
            Refresh();
        }

        private void Start()
        {
            if (noiseManager == null)
                noiseManager = NoiseManager.Instance;

            TrySubscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void TrySubscribe()
        {
            if (subscribed)
                return;

            if (noiseManager == null)
                noiseManager = NoiseManager.Instance;

            if (noiseManager == null)
                return;

            noiseManager.NoiseChanged += HandleNoiseChanged;
            subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed)
                return;

            if (noiseManager != null)
                noiseManager.NoiseChanged -= HandleNoiseChanged;

            subscribed = false;
        }

        private void HandleNoiseChanged(float current, float max)
        {
            Refresh(current, max);
        }

        private void Refresh()
        {
            if (noiseManager != null)
                Refresh(noiseManager.CurrentNoise, noiseManager.MaxNoise);
            else
                Refresh(0f, 100f);
        }

        private void Refresh(float current, float max)
        {
            float normalized = max <= 0f ? 0f : Mathf.Clamp01(current / max);

            if (noiseSlider != null)
                noiseSlider.value = normalized;

            if (noiseText != null)
                noiseText.text = $"{prefix}{Mathf.RoundToInt(current)}/{Mathf.RoundToInt(max)}";
        }
    }
}