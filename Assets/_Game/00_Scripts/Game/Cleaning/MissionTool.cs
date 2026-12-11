using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slafurry.Game.Cleaning
{
    /// <summary>
    /// A tool icon in the tool panel. Needs a DragItemTrigger on the same object
    /// for the dragging itself; this only says which tool it is and swaps to the
    /// "in hand" sprite while dragging. The DragItemTrigger glides it back to the
    /// panel after every use, so the tool can be reused.
    /// </summary>
    [RequireComponent(typeof(DragItemTrigger))]
    public class MissionTool : MonoBehaviour, IBeginDragHandler, IEndDragHandler
    {
        [SerializeField]
        private CleaningTool tool = CleaningTool.Duster;

        [SerializeField]
        private Image image;

        [Tooltip("Optional sprite shown while the tool is being dragged.")]
        [SerializeField]
        private Sprite inHandSprite;

        private Sprite _panelSprite;

        public CleaningTool Tool => tool;

        private void Awake()
        {
            if (image == null)
                image = GetComponent<Image>();
            if (image != null)
                _panelSprite = image.sprite;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (image != null && inHandSprite != null)
                image.sprite = inHandSprite;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (image != null && _panelSprite != null)
                image.sprite = _panelSprite;
        }

        private void OnDisable()
        {
            if (image != null && _panelSprite != null)
                image.sprite = _panelSprite;
        }

        /// <summary>The tool being dragged in this pointer event, if any.</summary>
        public static CleaningTool DraggedTool(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerDrag == null)
                return CleaningTool.None;

            var tool = eventData.pointerDrag.GetComponent<MissionTool>();
            return tool != null ? tool.Tool : CleaningTool.None;
        }
    }
}
