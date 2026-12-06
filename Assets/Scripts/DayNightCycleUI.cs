using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Skyfall.Environment
{
    /// <summary>
    /// Componente de UI que muestra el reloj del ciclo día/noche.
    /// Se actualiza automáticamente desde DayNightCycle.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Canvas))]
    public sealed class DayNightCycleUI : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("DayNightCycle de la escena (se auto-busca si está vacío).")]
        [SerializeField] private DayNightCycle dayNightCycle;

        [Header("Elementos de UI")]
        [SerializeField] private TextMeshProUGUI timeText;      // "08:30"
        [SerializeField] private TextMeshProUGUI phaseText;     // "Amanecer"
        [SerializeField] private TextMeshProUGUI dayText;       // "Día 3"
        [SerializeField] private Image sunIcon;                 // Icono opcional del sol/luna
        [SerializeField] private Slider dayProgressSlider;      // Barra de progreso del día (0-1)

        [Header("Formato")]
        [Tooltip("Formato 24h (true) o 12h con AM/PM (false).")]
        [SerializeField] private bool use24HourFormat = true;
        [Tooltip("Prefijo para el número de día.")]
        [SerializeField] private string dayPrefix = "Día ";

        private int _currentDay = 1;
        private float _lastHour = -1f;
        private Canvas _canvas;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            
            if (dayNightCycle == null)
                dayNightCycle = FindAnyObjectByType<DayNightCycle>();

            if (dayNightCycle != null)
            {
                dayNightCycle.OnHourChanged += OnHourChanged;
                UpdateDisplay(dayNightCycle.CurrentHour);
            }
            else
            {
                Debug.LogWarning("[DayNightCycleUI] No se encontró DayNightCycle en la escena.");
            }
        }

        private void OnDestroy()
        {
            if (dayNightCycle != null)
                dayNightCycle.OnHourChanged -= OnHourChanged;
        }

        private void Update()
        {
            if (dayNightCycle == null) return;
            UpdateDisplay(dayNightCycle.CurrentHour);
        }

        private void OnHourChanged(int hour)
        {
            if (_lastHour >= 23f && hour == 0)
            {
                _currentDay++;
                if (dayText != null)
                    dayText.text = dayPrefix + _currentDay;
            }
            _lastHour = hour;
        }

        private void UpdateDisplay(float currentHour)
        {
            if (timeText != null)
            {
                int hours = Mathf.FloorToInt(currentHour);
                int minutes = Mathf.FloorToInt((currentHour - hours) * 60f);

                if (use24HourFormat)
                {
                    timeText.text = $"{hours:00}:{minutes:00}";
                }
                else
                {
                    string ampm = hours >= 12 ? "PM" : "AM";
                    int displayHour = hours % 12;
                    if (displayHour == 0) displayHour = 12;
                    timeText.text = $"{displayHour:00}:{minutes:00} {ampm}";
                }
            }

            if (phaseText != null && dayNightCycle != null)
            {
                phaseText.text = GetPhaseNameSpanish(dayNightCycle.GetCurrentPhaseName(), currentHour);
            }

            if (dayProgressSlider != null)
            {
                dayProgressSlider.value = (currentHour % 24f) / 24f;
            }

            if (sunIcon != null && sunIcon.transform != null)
            {
                float rotation = (currentHour / 24f) * 360f - 90f;
                sunIcon.transform.rotation = Quaternion.Euler(0f, 0f, rotation);
            }
        }

        private string GetPhaseNameSpanish(string materialName, float hour)
        {
            if (hour >= 5f && hour < 8f) return "Amanecer";
            if (hour >= 8f && hour < 16f) return "Día";
            if (hour >= 16f && hour < 20f) return "Atardecer";
            return "Noche";
        }

        public void SetDayNightCycle(DayNightCycle cycle)
        {
            if (dayNightCycle != null)
                dayNightCycle.OnHourChanged -= OnHourChanged;

            dayNightCycle = cycle;

            if (dayNightCycle != null)
            {
                dayNightCycle.OnHourChanged += OnHourChanged;
                UpdateDisplay(dayNightCycle.CurrentHour);
            }
        }

        public void SetVisible(bool visible)
        {
            if (_canvas != null) _canvas.enabled = visible;
        }
    }
}