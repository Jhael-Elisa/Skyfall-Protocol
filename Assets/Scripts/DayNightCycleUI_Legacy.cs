using System;
using UnityEngine;
using UnityEngine.UI;

namespace Skyfall.Environment
{
    /// <summary>
    /// Versión alternativa usando Text estándar (UnityEngine.UI) en lugar de TextMeshPro.
    /// Úsalo si no tienes el paquete TextMeshPro instalado.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class DayNightCycleUI_Legacy : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private DayNightCycle dayNightCycle;

        [Header("Elementos de UI (Text estándar)")]
        [SerializeField] private Text timeText;
        [SerializeField] private Text phaseText;
        [SerializeField] private Text dayText;
        [SerializeField] private Image sunIcon;
        [SerializeField] private Slider dayProgressSlider;

        [Header("Formato")]
        [SerializeField] private bool use24HourFormat = true;
        [SerializeField] private string dayPrefix = "Día ";

        private int _currentDay = 1;
        private float _lastHour = -1f;
        private Canvas _canvas;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            if (dayNightCycle == null) dayNightCycle = FindAnyObjectByType<DayNightCycle>();

            if (dayNightCycle != null)
            {
                dayNightCycle.OnHourChanged += OnHourChanged;
                UpdateDisplay(dayNightCycle.CurrentHour);
            }
            else Debug.LogWarning("[DayNightCycleUI_Legacy] No se encontró DayNightCycle.");
        }

        private void OnDestroy()
        {
            if (dayNightCycle != null) dayNightCycle.OnHourChanged -= OnHourChanged;
        }

        private void Update()
        {
            if (dayNightCycle != null) UpdateDisplay(dayNightCycle.CurrentHour);
        }

        private void OnHourChanged(int hour)
        {
            if (_lastHour >= 23f && hour == 0)
            {
                _currentDay++;
                if (dayText != null) dayText.text = dayPrefix + _currentDay;
            }
            _lastHour = hour;
        }

        private void UpdateDisplay(float currentHour)
        {
            if (timeText != null)
            {
                int h = Mathf.FloorToInt(currentHour);
                int m = Mathf.FloorToInt((currentHour - h) * 60f);
                timeText.text = use24HourFormat ? $"{h:00}:{m:00}" : $"{(h%12==0?12:h%12):00}:{m:00} {(h>=12?"PM":"AM")}";
            }
            if (phaseText != null && dayNightCycle != null)
                phaseText.text = GetPhaseName(currentHour);
            if (dayProgressSlider != null) dayProgressSlider.value = (currentHour % 24f) / 24f;
            if (sunIcon != null) sunIcon.transform.rotation = Quaternion.Euler(0f, 0f, (currentHour/24f)*360f - 90f);
        }

        private string GetPhaseName(float hour)
        {
            if (hour >= 5f && hour < 8f) return "Amanecer";
            if (hour >= 8f && hour < 16f) return "Día";
            if (hour >= 16f && hour < 20f) return "Atardecer";
            return "Noche";
        }

        public void SetDayNightCycle(DayNightCycle cycle)
        {
            if (dayNightCycle != null) dayNightCycle.OnHourChanged -= OnHourChanged;
            dayNightCycle = cycle;
            if (dayNightCycle != null) { dayNightCycle.OnHourChanged += OnHourChanged; UpdateDisplay(dayNightCycle.CurrentHour); }
        }

        public void SetVisible(bool v) { if (_canvas != null) _canvas.enabled = v; }
    }
}