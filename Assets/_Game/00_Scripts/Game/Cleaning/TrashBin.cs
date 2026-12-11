using System;
using Slafurry.System.Audio;
using Slafurry.Utils.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Slafurry.Game.Cleaning
{
    /// <summary>A bin that accepts one trash category. Wrong items bounce back.</summary>
    public class TrashBin : MonoBehaviour, IDropHandler
    {
        [SerializeField]
        private TrashType accepts = TrashType.Organic;

        [SerializeField]
        private UIScalePunch punch;

        /// <summary>(bin, item) - the item was the wrong category.</summary>
        public event Action<TrashBin, TrashItem> WrongTrash;

        public TrashType Accepts => accepts;

        private void Awake()
        {
            if (punch == null)
                punch = GetComponent<UIScalePunch>();
        }

        public void OnDrop(PointerEventData eventData)
        {
            if (eventData.pointerDrag == null)
                return;

            var item = eventData.pointerDrag.GetComponent<TrashItem>();
            if (item == null || item.IsDone)
                return;

            if (item.Type != accepts)
            {
                // Not marking the drop as successful makes DragItemTrigger
                // glide the item back to where it was picked up.
                WrongTrash?.Invoke(this, item);
                return;
            }

            var drag = item.GetComponent<DragItemTrigger>();
            if (drag != null)
                drag.SetDropSuccess(transform);

            if (punch != null)
                punch.Play();
            if (AudioSystem.Instance != null)
                Audio.PlaySFX2D("Feedback", "MasukKotakSampah");

            item.Collect();
        }
    }
}
