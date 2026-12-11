using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Slafurry.System.Audio;
using Slafurry.System.Checkpoint;
using Slafurry.Utils.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Slafurry.Game.Cleaning
{
    /// <summary>
    /// Section 2 free-play mission: clean every area of the house with the tools
    /// learned in the tutorials. Shows one area at a time, the tools that area
    /// needs, a per-area progress bar, and the "mission complete" screen at the end.
    /// Progress is saved per task, so leaving and coming back keeps what was cleaned.
    /// </summary>
    public class CleaningMission : MonoBehaviour
    {
        private const int Section = 2;
        private const string TaskPrefix = "mission:";

        [Header("Areas")]
        [SerializeField]
        private MissionArea[] areas;

        [Header("Navigation")]
        [SerializeField]
        private Button previousButton;

        [SerializeField]
        private Button nextButton;

        [SerializeField]
        private TMP_Text areaNameText;

        [Tooltip("One image per area (same order); tinted to show which area is current.")]
        [SerializeField]
        private Image[] areaDots;

        [Tooltip("One checkmark per area (same order), shown when that area is clean.")]
        [SerializeField]
        private GameObject[] areaChecks;

        [SerializeField]
        private Color currentDotColor = Color.white;

        [SerializeField]
        private Color otherDotColor = new(0.55f, 0.55f, 0.55f, 0.6f);

        [Header("Progress")]
        [SerializeField]
        private Image progressFill;

        [SerializeField]
        private TMP_Text progressText;

        [Header("Tools")]
        [Tooltip("Every tool icon in the panel; only the ones the current area needs are shown.")]
        [SerializeField]
        private MissionTool[] tools;

        [Tooltip("Positions the visible tools are lined up on, top to bottom.")]
        [SerializeField]
        private RectTransform[] toolSlots;

        [Tooltip("Shown only in areas that have trash to sort.")]
        [SerializeField]
        private GameObject binsRoot;

        [Header("Feedback")]
        [SerializeField]
        private FeedbackManager feedback;

        [Tooltip("Seconds without progress before the needed tool starts pulsing.")]
        [SerializeField]
        private float hintDelay = 8f;

        [Header("Completion")]
        [SerializeField]
        private GameObject missionCompletePanel;

        [SerializeField]
        private UnityEvent onAreaCompleted;

        [SerializeField]
        private UnityEvent onMissionCompleted;

        private int _current;
        private float _lastProgressTime;
        private Coroutine _hintRoutine;
        private bool _completed;

        private void Start()
        {
            foreach (var area in areas)
            {
                area.Collect();
                area.Changed += OnAreaChanged;
                foreach (var spot in area.Tasks.OfType<CleanableSpot>())
                    spot.WrongTool += OnWrongTool;
            }

            foreach (
                var bin in binsRoot != null
                    ? binsRoot.GetComponentsInChildren<TrashBin>(true)
                    : new TrashBin[0]
            )
                bin.WrongTrash += OnWrongTrash;

            if (previousButton != null)
                previousButton.onClick.AddListener(() => ShowArea(_current - 1));
            if (nextButton != null)
                nextButton.onClick.AddListener(() => ShowArea(_current + 1));

            if (missionCompletePanel != null)
                missionCompletePanel.SetActive(false);

            RestoreProgress();
            ShowArea(FirstUnfinishedArea());
        }

        private void Update()
        {
            if (_completed || hintDelay <= 0f)
                return;

            if (_hintRoutine == null && Time.unscaledTime - _lastProgressTime > hintDelay)
                _hintRoutine = StartCoroutine(PulseHint());
        }

        // ── Areas ──────────────────────────────────────────────────

        /// <summary>Editor preview only: lay out an area without entering Play mode.</summary>
        public void PreviewArea(int index)
        {
            foreach (var area in areas)
                area.Collect();
            ShowArea(index);
        }

        public void ShowArea(int index)
        {
            if (areas == null || areas.Length == 0)
                return;

            _current = Mathf.Clamp(index, 0, areas.Length - 1);
            for (int i = 0; i < areas.Length; i++)
                areas[i].gameObject.SetActive(i == _current);

            MissionArea area = areas[_current];
            HashSet<CleaningTool> used = area.ToolsUsed();
            int slot = 0;
            foreach (var tool in tools)
            {
                if (tool == null)
                    continue;
                bool show = used.Contains(tool.Tool);
                tool.gameObject.SetActive(show);
                if (show && toolSlots != null && slot < toolSlots.Length)
                    tool.transform.position = toolSlots[slot++].position;
            }

            if (binsRoot != null)
                binsRoot.SetActive(area.HasTrash);

            if (previousButton != null)
                previousButton.gameObject.SetActive(_current > 0);
            if (nextButton != null)
                nextButton.gameObject.SetActive(_current < areas.Length - 1);
            if (areaNameText != null)
                areaNameText.text = area.DisplayName;

            ResetHint();
            RefreshProgress();
        }

        private int FirstUnfinishedArea()
        {
            for (int i = 0; i < areas.Length; i++)
                if (!areas[i].IsDone)
                    return i;
            return 0;
        }

        private void OnAreaChanged(MissionArea area)
        {
            ResetHint();
            SaveProgress();
            RefreshProgress();

            if (area.IsDone)
            {
                onAreaCompleted?.Invoke();
                if (feedback != null)
                    feedback.ShowCorrect();
                else if (AudioSystem.Instance != null)
                    Audio.PlaySFX2D("Feedback", "Benar");
            }

            if (!_completed && areas.All(a => a.IsDone))
                StartCoroutine(CompleteMission());
        }

        private void RefreshProgress()
        {
            MissionArea area = areas[_current];
            if (progressFill != null)
                progressFill.rectTransform.anchorMax = new Vector2(area.Progress, 1f);
            if (progressText != null)
                progressText.text = $"{Mathf.RoundToInt(area.Progress * 100f)}%";

            for (int i = 0; i < areas.Length; i++)
            {
                if (areaDots != null && i < areaDots.Length && areaDots[i] != null)
                    areaDots[i].color = i == _current ? currentDotColor : otherDotColor;
                if (areaChecks != null && i < areaChecks.Length && areaChecks[i] != null)
                    areaChecks[i].SetActive(areas[i].IsDone);
            }
        }

        private IEnumerator CompleteMission()
        {
            _completed = true;
            StopHint();

            var data =
                CheckpointManager.Instance != null
                    ? CheckpointManager.Instance.GetSectionData(Section)
                    : null;
            if (data != null)
            {
                data.isCompleted = true;
                CheckpointManager.Instance.SaveSectionData(Section);
                // Like Kegiatan Pagi: a finished activity starts again from the beginning
                // next time, instead of resuming into an already-clean house with no exit.
                ResetMissionProgress();
                CheckpointManager.Instance.ResetSectionProgress(Section);
            }

            // Let the last clean-up effect finish before covering the screen.
            yield return new WaitForSecondsRealtime(0.8f);

            if (AudioSystem.Instance != null)
                Audio.PlaySFX2D("Feedback", "Berhasil");

            if (missionCompletePanel != null)
                missionCompletePanel.SetActive(true);
            onMissionCompleted?.Invoke();
        }

        // ── Wrong answers ──────────────────────────────────────────

        private void OnWrongTool(CleanableSpot spot, CleaningTool tool)
        {
            ShowWrong();
            PunchTool(spot.NeededTool);
        }

        private void OnWrongTrash(TrashBin bin, TrashItem item)
        {
            ShowWrong();
        }

        // Shown where the child let go; FeedbackManager plays its own sound.
        private void ShowWrong()
        {
            if (feedback != null)
                feedback.ShowWrong();
            else if (AudioSystem.Instance != null)
                Audio.PlaySFX2D("Feedback", "Salah");
        }

        // ── Hints ─────────────────────────────────────────────────

        private void ResetHint()
        {
            _lastProgressTime = Time.unscaledTime;
            StopHint();
        }

        private void StopHint()
        {
            if (_hintRoutine != null)
            {
                StopCoroutine(_hintRoutine);
                _hintRoutine = null;
            }
        }

        private IEnumerator PulseHint()
        {
            while (true)
            {
                IMissionTask next = areas[_current].NextTask();
                if (next is CleanableSpot spot)
                    PunchTool(spot.NeededTool);
                else if (next is TrashItem trash)
                    Punch(trash.transform);

                yield return new WaitForSecondsRealtime(1.5f);
            }
        }

        private void PunchTool(CleaningTool tool)
        {
            foreach (var t in tools)
                if (t != null && t.Tool == tool && t.gameObject.activeInHierarchy)
                    Punch(t.transform);
        }

        private static void Punch(Transform target)
        {
            var punch = target.GetComponent<UIScalePunch>();
            if (punch != null)
                punch.Play();
        }

        // ── Save / load ───────────────────────────────────────────

        private void RestoreProgress()
        {
            var data =
                CheckpointManager.Instance != null
                    ? CheckpointManager.Instance.GetSectionData(Section)
                    : null;
            if (data == null || data.completedTasks == null)
                return;

            var done = new HashSet<string>(data.completedTasks);
            foreach (var area in areas)
            foreach (var task in area.Tasks)
                if (done.Contains(Key(area, task)))
                    task.RestoreDone();
        }

        private void SaveProgress()
        {
            var data =
                CheckpointManager.Instance != null
                    ? CheckpointManager.Instance.GetSectionData(Section)
                    : null;
            if (data == null)
                return;

            data.completedTasks ??= new List<string>();
            foreach (var area in areas)
            foreach (var task in area.Tasks)
            {
                string key = Key(area, task);
                if (task.IsDone && !data.completedTasks.Contains(key))
                    data.completedTasks.Add(key);
            }

            CheckpointManager.Instance.SaveSectionData(Section);
        }

        private static string Key(MissionArea area, IMissionTask task) =>
            $"{TaskPrefix}{area.AreaId}/{task.TaskId}";

        /// <summary>Clears saved mission progress (for a "play again" button).</summary>
        public void ResetMissionProgress()
        {
            var data =
                CheckpointManager.Instance != null
                    ? CheckpointManager.Instance.GetSectionData(Section)
                    : null;
            if (data?.completedTasks == null)
                return;
            data.completedTasks.RemoveAll(k => k.StartsWith(TaskPrefix));
            CheckpointManager.Instance.SaveSectionData(Section);
        }
    }
}
