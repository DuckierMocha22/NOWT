using System.Collections.Generic;
using UnityEngine;

namespace NOWT.UI
{
    /// <summary>Marks a NOWT menu's canvas, so GameNotices knows when a menu covers the game's popups.</summary>
    internal sealed class MenuMark : MonoBehaviour
    {
        private static readonly List<Canvas> open = new List<Canvas>();
        private Canvas canvas;
        private void OnEnable() { if (canvas == null) canvas = GetComponent<Canvas>(); open.Add(canvas); }
        private void OnDisable() => open.Remove(canvas);

        /// <summary>A NOWT menu sorted under this order is up.</summary>
        internal static bool AnyUnder(int order)
        {
            foreach (Canvas c in open) if (c != null && c.sortingOrder < order) return true;
            return false;
        }
    }
}
