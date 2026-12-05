using System;
using System.Collections.Generic;
using SpaceRace.Core;
using TMPro;
using UnityEngine;

namespace SpaceRace.UI
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI scoreValueText;
        [SerializeField] private TextMeshProUGUI bestOrTargetText;
        [SerializeField] private TextMeshProUGUI modeBadgeText;
        [SerializeField] private GameObject progressRoot;
        [SerializeField] private UnityEngine.UI.Image progressFill;
        [SerializeField] private TextMeshProUGUI progressPercentText;
        [SerializeField] private UnityEngine.UI.Button pauseButton;

        public event Action PauseClicked;

        public void Bind(
            TextMeshProUGUI scoreValue,
            TextMeshProUGUI bestOrTarget,
            TextMeshProUGUI modeBadge,
            GameObject progRoot,
            UnityEngine.UI.Image progFill,
            TextMeshProUGUI progText,
            UnityEngine.UI.Button pauseBtn)
        {
            scoreValueText = scoreValue;
            bestOrTargetText = bestOrTarget;
            modeBadgeText = modeBadge;
            progressRoot = progRoot;
            progressFill = progFill;
            progressPercentText = progText;
            pauseButton = pauseBtn;
            pauseButton.onClick.AddListener(() => PauseClicked?.Invoke());
        }

        public void ConfigureForRun(GameMode mode, LevelDefinition level, int bestEndlessScore)
        {
            if (mode == GameMode.Endless)
            {
                modeBadgeText.text = "ENDLESS";
                bestOrTargetText.text = $"BEST {bestEndlessScore}";
                progressRoot.SetActive(false);
            }
            else
            {
                modeBadgeText.text = level != null ? level.DisplayName.ToUpperInvariant() : "LEVEL";
                bestOrTargetText.text = level != null ? $"GOAL {Mathf.RoundToInt(level.TargetDistanceMeters)}M" : "";
                progressRoot.SetActive(true);
                SetProgress(0f);
            }
            SetScore(0);
        }

        public void SetScore(int score)
        {
            if (scoreValueText != null) scoreValueText.text = score.ToString("N0");
        }

        public void SetProgress(float progress01)
        {
            float p = Mathf.Clamp01(progress01);
            if (progressFill != null) progressFill.fillAmount = p;
            if (progressPercentText != null) progressPercentText.text = $"{Mathf.FloorToInt(p * 100f)}%";
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);
    }

    public sealed class TitleOverlayView : MonoBehaviour
    {
        private readonly List<UnityEngine.UI.Button> _modeButtons = new();
        private readonly List<UnityEngine.UI.Image> _modeBackgrounds = new();

        private TextMeshProUGUI _promptText;
        private TextMeshProUGUI _recordSummaryText;
        private UnityEngine.UI.Button _playButton;
        private UnityEngine.UI.Button _settingsButton;
        private NeonPaletteData _palette;

        public event Action PlayClicked;
        public event Action SettingsClicked;
        public event Action EndlessSelected;
        public event Action<int> LevelSelected;

        public void Bind(
            NeonPaletteData palette,
            TextMeshProUGUI promptText,
            TextMeshProUGUI recordSummaryText,
            UnityEngine.UI.Button playButton,
            UnityEngine.UI.Button settingsButton,
            IReadOnlyList<UnityEngine.UI.Button> modeButtons,
            IReadOnlyList<UnityEngine.UI.Image> modeBackgrounds)
        {
            _palette = palette;
            _promptText = promptText;
            _recordSummaryText = recordSummaryText;
            _playButton = playButton;
            _settingsButton = settingsButton;

            _modeButtons.Clear();
            _modeButtons.AddRange(modeButtons);
            _modeBackgrounds.Clear();
            _modeBackgrounds.AddRange(modeBackgrounds);

            _playButton.onClick.AddListener(() => PlayClicked?.Invoke());
            _settingsButton.onClick.AddListener(() => SettingsClicked?.Invoke());

            for (int i = 0; i < _modeButtons.Count; i++)
            {
                int captured = i;
                _modeButtons[i].onClick.AddListener(() =>
                {
                    if (captured == 0) EndlessSelected?.Invoke();
                    else LevelSelected?.Invoke(captured - 1);
                });
            }
        }

        public void RefreshSelection(GameMode mode, int levelIndex, IScoreService scoreService, IReadOnlyList<LevelDefinition> levels)
        {
            int activeBtn = mode == GameMode.Endless ? 0 : levelIndex + 1;
            for (int i = 0; i < _modeBackgrounds.Count; i++)
            {
                bool selected = i == activeBtn;
                Color selectedFill = new Color(_palette.ShipPrimary.r * 0.80f, _palette.ShipPrimary.g * 0.80f, _palette.ShipPrimary.b * 0.82f, 1f);
                _modeBackgrounds[i].color = selected ? selectedFill : _palette.UiPanel;
                var label = _modeButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                if (label != null)
                {
                    label.color = selected ? _palette.SpaceBackground : _palette.UiTextPrimary;
                }
            }

            if (_recordSummaryText != null && scoreService != null)
            {
                if (mode == GameMode.Endless)
                {
                    _recordSummaryText.text = $"ENDLESS BEST SCORE: {scoreService.BestEndlessScore:N0}";
                }
                else if (levels != null && levelIndex >= 0 && levelIndex < levels.Count)
                {
                    int bestPct = scoreService.GetLevelBestPercent(levels[levelIndex].Id);
                    _recordSummaryText.text = $"{levels[levelIndex].DisplayName.ToUpperInvariant()}  ·  BEST COMPLETION: {bestPct}%";
                }
            }
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        private void Update()
        {
            if (_promptText == null || !gameObject.activeInHierarchy) return;
            float pulse = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f));
            Color c = _palette.UiTextSecondary;
            c.a = pulse;
            _promptText.color = c;
        }
    }

    public sealed class PauseOverlayView : MonoBehaviour
    {
        public event Action ResumeClicked;
        public event Action RestartClicked;
        public event Action SettingsClicked;
        public event Action TitleClicked;

        public void Bind(
            UnityEngine.UI.Button resumeBtn,
            UnityEngine.UI.Button restartBtn,
            UnityEngine.UI.Button settingsBtn,
            UnityEngine.UI.Button titleBtn)
        {
            resumeBtn.onClick.AddListener(() => ResumeClicked?.Invoke());
            restartBtn.onClick.AddListener(() => RestartClicked?.Invoke());
            settingsBtn.onClick.AddListener(() => SettingsClicked?.Invoke());
            titleBtn.onClick.AddListener(() => TitleClicked?.Invoke());
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);
    }

    public sealed class SettingsOverlayView : MonoBehaviour
    {
        private UnityEngine.UI.Slider _musicSlider;
        private UnityEngine.UI.Slider _sfxSlider;
        private TextMeshProUGUI _musicValueText;
        private TextMeshProUGUI _sfxValueText;

        public event Action<float> MusicChanged;
        public event Action<float> SfxChanged;
        public event Action BackClicked;

        public void Bind(
            UnityEngine.UI.Slider musicSlider,
            UnityEngine.UI.Slider sfxSlider,
            TextMeshProUGUI musicValueText,
            TextMeshProUGUI sfxValueText,
            UnityEngine.UI.Button backButton)
        {
            _musicSlider = musicSlider;
            _sfxSlider = sfxSlider;
            _musicValueText = musicValueText;
            _sfxValueText = sfxValueText;

            _musicSlider.onValueChanged.AddListener(v =>
            {
                UpdatePercentLabel(_musicValueText, v);
                MusicChanged?.Invoke(v);
            });
            _sfxSlider.onValueChanged.AddListener(v =>
            {
                UpdatePercentLabel(_sfxValueText, v);
                SfxChanged?.Invoke(v);
            });
            backButton.onClick.AddListener(() => BackClicked?.Invoke());
        }

        public void SyncValues(float musicVol, float sfxVol)
        {
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(musicVol);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(sfxVol);
            UpdatePercentLabel(_musicValueText, musicVol);
            UpdatePercentLabel(_sfxValueText, sfxVol);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        private static void UpdatePercentLabel(TextMeshProUGUI label, float val)
        {
            if (label != null) label.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }
    }

    public sealed class EndOverlayView : MonoBehaviour
    {
        private Transform _cardTransform;
        private TextMeshProUGUI _headlineText;
        private TextMeshProUGUI _scoreText;
        private TextMeshProUGUI _bestText;
        private GameObject _newBestBadge;
        private UnityEngine.UI.Button _primaryButton;
        private TextMeshProUGUI _primaryButtonLabel;
        private NeonPaletteData _palette;

        public event Action RetryOrNextClicked;
        public event Action TitleClicked;

        public Transform CardTransform => _cardTransform;

        public void Bind(
            NeonPaletteData palette,
            Transform cardTransform,
            TextMeshProUGUI headlineText,
            TextMeshProUGUI scoreText,
            TextMeshProUGUI bestText,
            GameObject newBestBadge,
            UnityEngine.UI.Button primaryButton,
            TextMeshProUGUI primaryButtonLabel,
            UnityEngine.UI.Button titleButton)
        {
            _palette = palette;
            _cardTransform = cardTransform;
            _headlineText = headlineText;
            _scoreText = scoreText;
            _bestText = bestText;
            _newBestBadge = newBestBadge;
            _primaryButton = primaryButton;
            _primaryButtonLabel = primaryButtonLabel;

            _primaryButton.onClick.AddListener(() => RetryOrNextClicked?.Invoke());
            titleButton.onClick.AddListener(() => TitleClicked?.Invoke());
        }

        public void ShowResult(bool won, GameMode mode, LevelDefinition level, IScoreService scoreService)
        {
            if (won)
            {
                _headlineText.text = "SECTOR CLEARED";
                _headlineText.color = _palette.GoalAccent;
                _primaryButtonLabel.text = "PLAY AGAIN";
            }
            else
            {
                _headlineText.text = "SIGNAL LOST";
                _headlineText.color = _palette.HazardPrimary;
                _primaryButtonLabel.text = "RETRY RUN";
            }

            _scoreText.text = mode == GameMode.Endless
                ? $"SCORE: {scoreService.CurrentScore:N0}   ({scoreService.DistanceMeters:F0}M)"
                : $"DISTANCE: {scoreService.DistanceMeters:F0}M   ({Mathf.FloorToInt(scoreService.Progress01 * 100f)}%)";

            if (mode == GameMode.Endless)
            {
                _bestText.text = $"BEST SCORE: {scoreService.BestEndlessScore:N0}";
            }
            else if (level != null)
            {
                _bestText.text = $"SECTOR BEST: {scoreService.GetLevelBestPercent(level.Id)}%";
            }

            if (_newBestBadge != null)
            {
                _newBestBadge.SetActive(scoreService.IsNewBest);
            }

            gameObject.SetActive(true);
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);
    }
}
