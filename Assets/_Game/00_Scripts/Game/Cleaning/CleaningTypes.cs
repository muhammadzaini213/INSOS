using System;

namespace Slafurry.Game.Cleaning
{
    /// <summary>Tools the player can drag from the tool panel onto dirt.</summary>
    public enum CleaningTool
    {
        None = 0,
        Duster = 1, // kemoceng - spider webs
        Spray = 2, // semprotan - first step on dusty glass
        Cloth = 3, // lap - second step on dusty glass
        Broom = 4, // sapu ijuk - floor dirt
        Rake = 5, // sapu lidi - fallen leaves
        Mop = 6, // pel - water spills
    }

    /// <summary>Trash categories, matching the three bins taught in the tutorial.</summary>
    public enum TrashType
    {
        Organic = 0, // hijau
        Inorganic = 1, // kuning
        Hazardous = 2, // merah (B3)
    }

    /// <summary>One cleanable thing inside a mission area (a dirty spot or a piece of trash).</summary>
    public interface IMissionTask
    {
        string TaskId { get; }
        bool IsDone { get; }
        event Action<IMissionTask> Completed;

        /// <summary>Show this task as already done, without effects (used when loading progress).</summary>
        void RestoreDone();
    }
}
