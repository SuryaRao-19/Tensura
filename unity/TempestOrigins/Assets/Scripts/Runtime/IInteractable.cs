using UnityEngine;

namespace TempestOrigins.Runtime
{
    /// <summary>
    /// Unified world interaction contract for Shrines, Portals, NPCs, Seals, and future props.
    /// </summary>
    public interface IInteractable
    {
        string Label { get; }
        Vector2 Position { get; }
        float Range { get; }
        Color HighlightColor { get; }
        void Interact();
    }
}
