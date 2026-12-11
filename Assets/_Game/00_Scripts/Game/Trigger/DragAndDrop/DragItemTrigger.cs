using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

[RequireComponent(typeof(RectTransform))]
[RequireComponent(typeof(CanvasGroup))]
public class DragItemTrigger : BaseTrigger, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Drag")]
    [SerializeField]
    private Canvas canvas;

    [SerializeField]
    private bool canDrag = true;

    [Header("Events")]
    [SerializeField]
    private UnityEvent onDragStart;

    [SerializeField]
    private UnityEvent onDragEnd;

    [SerializeField]
    private UnityEvent onDropSuccess;

    [SerializeField]
    private UnityEvent onDropFailed;

    [Header("Smoothing")]
    [SerializeField]
    [Range(0.5f, 1f)]
    private float smoothFactor = 0.9f;

    [Header("Return")]
    [Tooltip("Seconds to glide back after a failed drop. 0 = snap instantly.")]
    [SerializeField]
    [Min(0f)]
    private float returnDuration = 0.18f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;

    private Transform originalParent;
    private Vector2 originalPosition;
    private int originalSiblingIndex;
    private Coroutine returnRoutine;

    private bool isDragging;
    private bool dropSuccess;
    private Vector2 lastDelta;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (canvas == null)
        {
            canvas = GetComponentInParent<Canvas>();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!canDrag)
            return;

        if (!CanTrigger())
            return;

        // Grabbed again while still gliding back: finish the return first so
        // the original parent/position are recorded correctly.
        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
            SnapToOriginal();
        }

        isDragging = true;
        dropSuccess = false;
        lastDelta = Vector2.zero;

        originalParent = transform.parent;
        originalPosition = rectTransform.anchoredPosition;
        originalSiblingIndex = transform.GetSiblingIndex();

        canvasGroup.alpha = 0.7f;
        canvasGroup.blocksRaycasts = false;

        transform.SetParent(canvas.transform);
        transform.SetAsLastSibling();

        onDragStart?.Invoke();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        lastDelta = Vector2.Lerp(lastDelta, eventData.delta, smoothFactor);

        rectTransform.anchoredPosition += lastDelta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
            return;

        isDragging = false;

        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;

        if (!dropSuccess)
        {
            ReturnToOriginal(animate: true);
            onDropFailed?.Invoke();
        }

        onDragEnd?.Invoke();

        AddTriggerCount();
    }

    public void SetDropSuccess(Transform dropZone)
    {
        dropSuccess = true;

        transform.SetParent(dropZone);

        rectTransform.anchoredPosition = Vector2.zero;

        onDropSuccess?.Invoke();
    }

    public void ReturnToOriginalPosition() => ReturnToOriginal(animate: false);

    private void ReturnToOriginal(bool animate)
    {
        if (originalParent == null)
            return;

        if (returnRoutine != null)
        {
            StopCoroutine(returnRoutine);
            returnRoutine = null;
        }

        if (!animate || returnDuration <= 0f || !isActiveAndEnabled)
        {
            SnapToOriginal();
            return;
        }

        returnRoutine = StartCoroutine(GlideBack());
    }

    private IEnumerator GlideBack()
    {
        // Re-parent first (keeping the on-screen position) so the item keeps
        // its original slot/sibling order, then glide to its original spot.
        transform.SetParent(originalParent, worldPositionStays: true);
        transform.SetSiblingIndex(originalSiblingIndex);

        Vector2 from = rectTransform.anchoredPosition;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / returnDuration;
            float eased = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f); // ease-out cubic
            rectTransform.anchoredPosition = Vector2.LerpUnclamped(from, originalPosition, eased);
            yield return null;
        }

        rectTransform.anchoredPosition = originalPosition;
        returnRoutine = null;
    }

    private void SnapToOriginal()
    {
        transform.SetParent(originalParent);
        transform.SetSiblingIndex(originalSiblingIndex);
        rectTransform.anchoredPosition = originalPosition;
    }

    private void OnDisable()
    {
        // Hidden mid-drag (e.g. by an onCorrectDrop event): OnEndDrag never
        // arrives, so restore the visual state here or the item comes back
        // semi-transparent and click-through when re-enabled.
        if (isDragging)
        {
            isDragging = false;
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;
        }

        // Hidden mid-glide: the coroutine is stopped by Unity; the item is
        // already under its original parent, so just finish the move.
        if (returnRoutine != null)
        {
            returnRoutine = null;
            rectTransform.anchoredPosition = originalPosition;
        }
    }

    public void SetCanDrag(bool value)
    {
        canDrag = value;
    }

    public bool IsDragging()
    {
        return isDragging;
    }
}
