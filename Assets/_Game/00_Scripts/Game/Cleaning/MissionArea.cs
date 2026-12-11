using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Slafurry.Game.Cleaning
{
    /// <summary>
    /// One room/area of the house (front yard, garden, bedroom, ...).
    /// Every IMissionTask below it counts toward this area's progress.
    /// </summary>
    public class MissionArea : MonoBehaviour
    {
        [SerializeField]
        private string areaId = "area";

        [SerializeField]
        private string displayName = "Area";

        private readonly List<IMissionTask> _tasks = new();

        public string AreaId => areaId;
        public string DisplayName => displayName;
        public IReadOnlyList<IMissionTask> Tasks => _tasks;
        public bool HasTrash => _tasks.OfType<TrashItem>().Any();
        public bool IsDone => _tasks.All(t => t.IsDone);

        public float Progress =>
            _tasks.Count == 0 ? 1f : _tasks.Count(t => t.IsDone) / (float)_tasks.Count;

        /// <summary>(area) - one of this area's tasks was completed.</summary>
        public event Action<MissionArea> Changed;

        private bool _collected;

        public void Collect()
        {
            if (_collected)
                return;
            _collected = true;

            foreach (var behaviour in GetComponentsInChildren<MonoBehaviour>(true))
                if (behaviour is IMissionTask task)
                {
                    _tasks.Add(task);
                    task.Completed += _ => Changed?.Invoke(this);
                }
        }

        /// <summary>Tools needed by the spots that are not clean yet, in panel order.</summary>
        public HashSet<CleaningTool> ToolsUsed()
        {
            var tools = new HashSet<CleaningTool>();
            foreach (var spot in _tasks.OfType<CleanableSpot>())
            foreach (var tool in spot.AllTools())
                tools.Add(tool);
            return tools;
        }

        /// <summary>The first task not done yet, for hints.</summary>
        public IMissionTask NextTask() => _tasks.FirstOrDefault(t => !t.IsDone);
    }
}
