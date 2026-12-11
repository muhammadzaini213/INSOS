using System;
using System.Collections;
using System.Collections.Generic;
using Slafurry.System.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slafurry.Game.Cleaning
{
    /// <summary>
    /// A dirty spot (dusty glass, spider web, leaves, floor dirt, spill).
    /// The player cleans it by rubbing the right tool over it, step by step
    /// (e.g. glass: Spray, then Cloth). Dropping the right tool on it also
    /// counts, so a child who only taps-and-drops still makes progress.
    /// </summary>
    public class CleanableSpot : MonoBehaviour, IMissionTask, IPointerMoveHandler, IDropHandler
    {
        [Serializable]
        public class Step
        {
            public CleaningTool tool = CleaningTool.Duster;

            [Tooltip("Pointer distance (canvas units) of rubbing needed to finish this step.")]
            [Min(1f)]
            public float rubDistance = 900f;

            [Tooltip("Does this step make the dirt fade away? (Spray does not, Cloth does.)")]
            public bool fadesDirt = true;

            [Tooltip(
                "Optional object shown once this step is done (e.g. water drops after spraying)."
            )]
            public GameObject showWhenDone;

            public string sfxCategory = "Activity";
            public string sfxEffect = "Kemoceng";
        }

        [SerializeField]
        private string taskId = "spot";

        [SerializeField]
        private Image dirtImage;

        [SerializeField]
        private Step[] steps = { new Step() };

        [Tooltip("Share of a step completed by simply dropping the right tool here.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float dropProgress = 0.34f;

        [SerializeField]
        private float fadeOutDuration = 0.35f;

        public event Action<IMissionTask> Completed;

        /// <summary>Fired when a tool that is not the one needed now is dropped here.</summary>
        public event Action<CleanableSpot, CleaningTool> WrongTool;

        public string TaskId => taskId;
        public bool IsDone { get; private set; }
        public CleaningTool NeededTool =>
            IsDone || _stepIndex >= steps.Length ? CleaningTool.None : steps[_stepIndex].tool;

        private int _stepIndex;
        private float _stepProgress;
        private float _nextSfxAt;
        private Canvas _canvas;
        private RectTransform _rect;

        private void Awake()
        {
            _rect = transform as RectTransform;
            _canvas = GetComponentInParent<Canvas>();
            if (dirtImage == null)
                dirtImage = GetComponent<Image>();

            foreach (var step in steps)
                if (step.showWhenDone != null)
                    step.showWhenDone.SetActive(false);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (!IsCorrectTool(eventData))
                return;

            float scale = _canvas != null ? _canvas.scaleFactor : 1f;
            AddProgress(eventData.delta.magnitude / scale / steps[_stepIndex].rubDistance);
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (IsDone)
                return;

            CleaningTool dragged = MissionTool.DraggedTool(eventData);
            if (dragged == CleaningTool.None)
                return;

            if (dragged != NeededTool)
            {
                WrongTool?.Invoke(this, dragged);
                return;
            }

            AddProgress(dropProgress);
        }

        /// <summary>Every tool this spot needs, in order.</summary>
        public IEnumerable<CleaningTool> AllTools()
        {
            foreach (var step in steps)
                yield return step.tool;
        }

        private bool IsCorrectTool(PointerEventData eventData) =>
            !IsDone && MissionTool.DraggedTool(eventData) == NeededTool;

        private void AddProgress(float amount)
        {
            if (amount <= 0f)
                return;

            Step step = steps[_stepIndex];
            _stepProgress = Mathf.Clamp01(_stepProgress + amount);

            if (_stepProgress >= _nextSfxAt)
            {
                _nextSfxAt += 0.34f;
                PlaySfx(step.sfxCategory, step.sfxEffect);
            }

            if (step.fadesDirt)
                SetDirtAlpha(1f - _stepProgress * 0.85f);

            if (_stepProgress < 1f)
                return;

            if (step.showWhenDone != null)
                step.showWhenDone.SetActive(true);

            _stepIndex++;
            _stepProgress = 0f;
            _nextSfxAt = 0f;

            if (_stepIndex >= steps.Length)
                Finish();
        }

        private void Finish()
        {
            IsDone = true;
            PlaySfx("Ambient", "SuaraBersih");
            StartCoroutine(FadeOutAndHide());
            Completed?.Invoke(this);
        }

        public void RestoreDone()
        {
            IsDone = true;
            _stepIndex = steps.Length;
            HideAll();
        }

        private IEnumerator FadeOutAndHide()
        {
            float from = dirtImage != null ? dirtImage.color.a : 1f;
            float t = 0f;
            while (t < 1f && fadeOutDuration > 0f)
            {
                t += Time.unscaledDeltaTime / fadeOutDuration;
                SetDirtAlpha(Mathf.Lerp(from, 0f, t));
                foreach (var step in steps)
                    SetGroupAlpha(step.showWhenDone, 1f - t);
                yield return null;
            }

            HideAll();
        }

        private void HideAll()
        {
            foreach (var step in steps)
                if (step.showWhenDone != null)
                    step.showWhenDone.SetActive(false);
            gameObject.SetActive(false);
        }

        private void SetDirtAlpha(float alpha)
        {
            if (dirtImage == null)
                return;
            Color c = dirtImage.color;
            c.a = alpha;
            dirtImage.color = c;
        }

        private static void SetGroupAlpha(GameObject go, float alpha)
        {
            if (go == null || !go.activeSelf)
                return;
            foreach (var graphic in go.GetComponentsInChildren<Graphic>())
            {
                Color c = graphic.color;
                c.a = alpha;
                graphic.color = c;
            }
        }

        private static void PlaySfx(string category, string effect)
        {
            if (
                string.IsNullOrEmpty(category)
                || string.IsNullOrEmpty(effect)
                || AudioSystem.Instance == null
            )
                return;
            Audio.PlaySFX2D(category, effect);
        }
    }
}
