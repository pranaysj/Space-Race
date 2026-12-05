using System.Collections;
using SpaceRace.Core;
using UnityEngine;

namespace SpaceRace.UI
{
    public sealed class GameUiPresenter : MonoBehaviour
    {
        private UiHierarchyRefs _refs;
        private IGameShellController _shell;
        private IGameLoopEvents _events;
        private IScoreService _scoreService;
        private IAudioService _audio;
        private NeonPaletteData _palette;
        private RunState _returnStateFromSettings = RunState.Title;

        public UiHierarchyRefs Refs => _refs;

        public void Initialize(
            UiHierarchyRefs refs,
            IGameShellController shell,
            IGameLoopEvents events,
            IScoreService scoreService,
            IAudioService audio,
            NeonPaletteData palette)
        {
            _refs = refs;
            _shell = shell;
            _events = events;
            _scoreService = scoreService;
            _audio = audio;
            _palette = palette;

            WireUiEvents();
            WireGameEvents();

            _refs.Title.RefreshSelection(_shell.SelectedMode, _shell.SelectedLevelIndex, _scoreService, _shell.Levels);
            ApplyState(RunState.Title);
        }

        private void WireUiEvents()
        {
            _refs.Title.EndlessSelected += () =>
            {
                _audio?.PlayUiClick();
                _shell.SelectEndlessMode();
                _refs.Title.RefreshSelection(_shell.SelectedMode, _shell.SelectedLevelIndex, _scoreService, _shell.Levels);
            };
            _refs.Title.LevelSelected += idx =>
            {
                _audio?.PlayUiClick();
                _shell.SelectLevel(idx);
                _refs.Title.RefreshSelection(_shell.SelectedMode, _shell.SelectedLevelIndex, _scoreService, _shell.Levels);
            };
            _refs.Title.PlayClicked += () =>
            {
                _audio?.PlayUiClick();
                _shell.StartRun();
            };
            _refs.Title.SettingsClicked += () =>
            {
                _audio?.PlayUiClick();
                OpenSettings(RunState.Title);
            };

            _refs.Hud.PauseClicked += () =>
            {
                _audio?.PlayUiClick();
                _shell.TogglePause();
            };

            _refs.Pause.ResumeClicked += () =>
            {
                _audio?.PlayUiClick();
                _shell.TogglePause();
            };
            _refs.Pause.RestartClicked += () =>
            {
                _audio?.PlayUiClick();
                _shell.StartRun();
            };
            _refs.Pause.SettingsClicked += () =>
            {
                _audio?.PlayUiClick();
                OpenSettings(RunState.Paused);
            };
            _refs.Pause.TitleClicked += () =>
            {
                _audio?.PlayUiClick();
                _shell.ReturnToTitle();
            };

            _refs.Settings.MusicChanged += vol => { if (_audio != null) _audio.MusicVolume = vol; };
            _refs.Settings.SfxChanged += vol => { if (_audio != null) _audio.SfxVolume = vol; };
            _refs.Settings.BackClicked += () =>
            {
                _audio?.PlayUiClick();
                _refs.Settings.SetVisible(false);
                if (_returnStateFromSettings == RunState.Title) _refs.Title.SetVisible(true);
                else _refs.Pause.SetVisible(true);
            };

            _refs.End.RetryOrNextClicked += () =>
            {
                _audio?.PlayUiClick();
                _shell.StartRun();
            };
            _refs.End.TitleClicked += () =>
            {
                _audio?.PlayUiClick();
                _shell.ReturnToTitle();
            };
        }

        private void WireGameEvents()
        {
            _events.StateChanged += ApplyState;
            _events.ScoreChanged += score => _refs.Hud.SetScore(score);
            _events.ProgressChanged += progress => _refs.Hud.SetProgress(progress);
            _events.Crashed += () => StartCoroutine(FlashRoutine(_palette.HazardPrimary, 0.45f, 0.16f));
            _events.LevelCompleted += () => StartCoroutine(FlashRoutine(_palette.GoalAccent, 0.55f, 0.22f));
        }

        private void OpenSettings(RunState fromState)
        {
            _returnStateFromSettings = fromState;
            _refs.Title.SetVisible(false);
            _refs.Pause.SetVisible(false);
            if (_audio != null)
            {
                _refs.Settings.SyncValues(_audio.MusicVolume, _audio.SfxVolume);
            }
            _refs.Settings.SetVisible(true);
        }

        private void ApplyState(RunState state)
        {
            _refs.Settings.SetVisible(false);
            _refs.Title.SetVisible(state == RunState.Title);
            _refs.Hud.SetVisible(state == RunState.Playing || state == RunState.Paused);
            _refs.Pause.SetVisible(state == RunState.Paused);

            if (state == RunState.Title)
            {
                _refs.End.SetVisible(false);
                _refs.Title.RefreshSelection(_shell.SelectedMode, _shell.SelectedLevelIndex, _scoreService, _shell.Levels);
            }
            else if (state == RunState.Playing)
            {
                _refs.End.SetVisible(false);
                LevelDefinition level = _shell.SelectedMode == GameMode.Level && _shell.Levels != null
                    ? _shell.Levels[Mathf.Clamp(_shell.SelectedLevelIndex, 0, _shell.Levels.Count - 1)]
                    : null;
                _refs.Hud.ConfigureForRun(_shell.SelectedMode, level, _scoreService.BestEndlessScore);
            }
            else if (state == RunState.Won || state == RunState.Lost)
            {
                LevelDefinition level = _shell.SelectedMode == GameMode.Level && _shell.Levels != null
                    ? _shell.Levels[Mathf.Clamp(_shell.SelectedLevelIndex, 0, _shell.Levels.Count - 1)]
                    : null;
                _refs.End.ShowResult(state == RunState.Won, _shell.SelectedMode, level, _scoreService);
                if (_refs.End.CardTransform != null)
                {
                    StartCoroutine(ScalePopRoutine(_refs.End.CardTransform, 0.28f));
                }
            }
        }

        private IEnumerator ScalePopRoutine(Transform target, float duration)
        {
            float elapsed = 0f;
            target.localScale = Vector3.zero;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float s = Ease.OutBack(Mathf.Clamp01(elapsed / duration));
                target.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            target.localScale = Vector3.one;
        }

        private IEnumerator FlashRoutine(Color color, float startAlpha, float duration)
        {
            if (_refs.FlashOverlay == null) yield break;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Ease.OutCubic(Mathf.Clamp01(elapsed / duration));
                Color c = color;
                c.a = Mathf.Lerp(startAlpha, 0f, t);
                _refs.FlashOverlay.color = c;
                yield return null;
            }
            Color done = color;
            done.a = 0f;
            _refs.FlashOverlay.color = done;
        }
    }
}

