using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace NOWT.UI
{
    /// <summary>
    /// The game's aircraft damage diagram (StatusDisplay, parented to FlightHud.statusAnchor) is kept,
    /// but moved so it sits just above the minimap frame, right-aligned with it.
    /// The anchor's original position is restored when the new HUD hides.
    /// </summary>
    internal class StatusDisplayMover
    {
        private static readonly AccessTools.FieldRef<Aircraft, StatusDisplay> StatusRef =
            AccessTools.FieldRefAccess<Aircraft, StatusDisplay>("statusDisplay");
        private static readonly AccessTools.FieldRef<StatusDisplay, Image> BackgroundRef =
            AccessTools.FieldRefAccess<StatusDisplay, Image>("aircraftBackground");
        private static readonly AccessTools.FieldRef<StatusDisplay, float> TimerRef =
            AccessTools.FieldRefAccess<StatusDisplay, float>("displayTimer");

        private readonly RectTransform slot; // bottom-right corner the diagram should sit on
        private readonly Vector3[] corners = new Vector3[4];
        private Transform anchor;
        private Vector3 origPos;
        private bool moved;

        public StatusDisplayMover(Transform parent)
        {
            // Above the minimap frame (32 from the bottom, MinimapFrame.H tall), with a 12px gap.
            slot = Ui.Place(Ui.Rect("StatusSlot", parent), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-97, 415), Vector2.zero); // design: diagram's bottom-right corner
        }

        public void Update(Aircraft ac)
        {
            StatusDisplay sd = StatusRef(ac);
            KeepVisible(sd);
            if (!Plugin.Cfg.HudMoveDamage.Value) { Restore(); return; }
            FlightHud fh = SceneSingleton<FlightHud>.i;
            if (fh == null || fh.statusAnchor == null || sd == null) return;

            if (anchor != fh.statusAnchor) { Restore(); anchor = fh.statusAnchor; }
            if (!moved) { origPos = anchor.localPosition; moved = true; }

            Image bg = BackgroundRef(sd);
            RectTransform rt = bg != null ? bg.rectTransform : sd.transform as RectTransform;
            if (rt == null) return;
            Canvas canvas = rt.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            // Current bottom-right of the diagram on screen (min x/y over corners: handles any flip).
            rt.GetWorldCorners(corners);
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            foreach (Vector3 c in corners)
            {
                Vector2 s = RectTransformUtility.WorldToScreenPoint(cam, c);
                min = Vector2.Min(min, s);
                max = Vector2.Max(max, s);
            }
            Vector2 have = new Vector2(max.x, min.y);
            Vector2 want = slot.position; // our canvas is an overlay: world position = screen pixels

            var parent = anchor.parent as RectTransform;
            if (parent == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, want, cam, out Vector2 a)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, have, cam, out Vector2 b))
            {
                Vector2 d = a - b;
                if (d.sqrMagnitude > 0.01f) anchor.localPosition += new Vector3(d.x, d.y, 0f);
            }
        }

        /// <summary>
        /// The game shows the diagram after a hit and fades it out over displayTimer (10 s at full,
        /// alpha = timer * 0.1), then disables the component. Holding the timer at 10 keeps it fully
        /// shown; damaged parts keep their own alpha (1 - condition), as in the game's fresh display.
        /// </summary>
        private static void KeepVisible(StatusDisplay sd)
        {
            if (!Plugin.Cfg.HudDamageAlwaysOn.Value || sd == null) return;
            try
            {
                if (TimerRef(sd) < 10f) TimerRef(sd) = 10f;
                if (!sd.enabled) sd.enabled = true;
            }
            catch { /* field renamed in an update: leave the game's behaviour */ }
        }

        public void Restore()
        {
            if (!moved) return;
            moved = false;
            if (anchor != null) anchor.localPosition = origPos;
        }
    }
}
