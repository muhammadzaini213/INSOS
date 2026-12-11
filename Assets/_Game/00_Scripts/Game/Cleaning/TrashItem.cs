using System;
using UnityEngine;

namespace Slafurry.Game.Cleaning
{
    /// <summary>
    /// A piece of trash lying in an area. Needs a DragItemTrigger on the same
    /// object; TrashBin decides whether it went into the right bin.
    /// </summary>
    [RequireComponent(typeof(DragItemTrigger))]
    public class TrashItem : MonoBehaviour, IMissionTask
    {
        [SerializeField]
        private string taskId = "trash";

        [SerializeField]
        private TrashType type = TrashType.Inorganic;

        public event Action<IMissionTask> Completed;

        public string TaskId => taskId;
        public TrashType Type => type;
        public bool IsDone { get; private set; }

        /// <summary>Called by the bin when the item went into the right one.</summary>
        public void Collect()
        {
            if (IsDone)
                return;

            IsDone = true;
            gameObject.SetActive(false);
            Completed?.Invoke(this);
        }

        public void RestoreDone()
        {
            IsDone = true;
            gameObject.SetActive(false);
        }
    }
}
