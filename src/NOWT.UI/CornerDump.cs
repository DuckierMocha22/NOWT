using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace NOWT.UI
{
    /// <summary>
    /// F9: write everything that could be drawing in the screen corners to the log
    /// (canvases, UI images touching the corners, cameras that draw to the screen, meshes near the camera).
    /// Used to track down overlays the mod can't identify from the code alone.
    /// </summary>
    internal static class CornerDump
    {
        public static void Run()
        {
            var sb = new StringBuilder("HUD DUMP (F9)\n");
            float W = Screen.width, H = Screen.height;
            Vector2 nose = new Vector2(W / 2, H / 2);
            var csm0 = SceneSingleton<CameraStateManager>.i;
            if (csm0 != null && csm0.mainCamera != null && GameManager.GetLocalAircraft(out Aircraft ac0) && ac0 != null && ac0.cockpit != null)
            {
                Vector3 sp = csm0.mainCamera.WorldToScreenPoint(ac0.cockpit.transform.position + ac0.cockpit.transform.forward * 2000f);
                if (sp.z > 0) nose = sp;
            }
            var probes = new[] { new Vector2(W * 0.95f, H * 0.97f), new Vector2(W * 0.05f, H * 0.05f), new Vector2(W / 2, H / 2), nose };
            var probeNames = new[] { "TOP-RIGHT", "BOTTOM-LEFT", "CENTRE", "NOSE" };
            float hitRadius = 30f * H / 1080f; // centre/nose probes: anything within ~30px

            sb.AppendLine($"Screen {W}x{H}");
            sb.AppendLine("-- Root canvases --");
            foreach (Canvas cv in Object.FindObjectsOfType<Canvas>())
            {
                if (!cv.isRootCanvas) continue;
                Camera c = cv.worldCamera;
                sb.AppendLine($"  {Path(cv.transform)} mode={cv.renderMode} enabled={cv.enabled} order={cv.sortingOrder} cam={(c != null ? c.name + (c.targetTexture != null ? "(->texture)" : "(->screen)") : "none")}");
            }

            sb.AppendLine("-- UI graphics at the corners, screen centre and nose --");
            foreach (Graphic g in Object.FindObjectsOfType<Graphic>())
            {
                if (!g.enabled || g.canvas == null || g.color.a < 0.02f) continue;
                Canvas root = g.canvas.rootCanvas;
                if (root.name.StartsWith("NOWT") || root.renderMode == RenderMode.WorldSpace) continue;
                Camera cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
                for (int i = 0; i < probes.Length; i++)
                {
                    bool hit = RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, probes[i], cam);
                    if (!hit && i >= 2)
                    {
                        Vector2 gp = RectTransformUtility.WorldToScreenPoint(cam, g.rectTransform.position);
                        hit = Vector2.Distance(gp, probes[i]) < hitRadius;
                    }
                    if (!hit) continue;
                    if (i >= 2 && g.rectTransform.rect.width * g.canvas.scaleFactor > W * 0.5f) continue; // skip full-screen layers
                    string sprite = g is Image im && im.sprite != null ? im.sprite.name : g.mainTexture != null ? g.mainTexture.name : "-";
                    sb.AppendLine($"  {probeNames[i]}: {Path(g.transform)} [{g.GetType().Name}] colour={g.color} sprite={sprite} canvas={root.name}/{root.renderMode} active={g.gameObject.activeInHierarchy}");
                }
            }

            sb.AppendLine("-- Visible green game graphics (anywhere on screen) --");
            foreach (Graphic g in Object.FindObjectsOfType<Graphic>())
            {
                if (!g.enabled || !g.gameObject.activeInHierarchy || g.canvas == null) continue;
                Color col = g.color;
                if (col.g < col.r + 0.3f || col.g < col.b + 0.3f) continue; // green only
                Canvas root = g.canvas.rootCanvas;
                if (root.name.StartsWith("NOWT")) continue;
                float a = col.a * g.canvasRenderer.GetAlpha();
                for (Transform t = g.transform; t != null; t = t.parent)
                    foreach (CanvasGroup cg in t.GetComponents<CanvasGroup>()) a *= cg.alpha;
                if (a < 0.02f) continue;
                Camera cam = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
                Vector2 sp = RectTransformUtility.WorldToScreenPoint(cam, g.rectTransform.position);
                if (sp.x < 0 || sp.y < 0 || sp.x > W || sp.y > H) continue;
                string sprite = g is Image im2 && im2.sprite != null ? im2.sprite.name : g.mainTexture != null ? g.mainTexture.name : "-";
                Vector2 size = g.rectTransform.rect.size * g.rectTransform.lossyScale / Mathf.Max(root.transform.lossyScale.x, 1e-6f);
                string owner = "";
                foreach (MonoBehaviour mb in g.GetComponentsInParent<MonoBehaviour>(true))
                    if (!(mb is Graphic) && mb.GetType().Namespace == null) { owner = mb.GetType().Name; break; }
                sb.AppendLine($"  {Path(g.transform)} [{g.GetType().Name}] at=({sp.x:F0},{sp.y:F0}) size=({size.x:F0}x{size.y:F0}) alpha={a:F2} colour={col} sprite={sprite} owner={owner} canvas={root.name}/{root.renderMode}");
            }

            sb.AppendLine("-- Visible line / trail renderers (3D) --");
            foreach (LineRenderer lr in Object.FindObjectsOfType<LineRenderer>())
                if (lr.enabled && lr.isVisible)
                    sb.AppendLine($"  {Path(lr.transform)} [LineRenderer] points={lr.positionCount} colour={lr.startColor} mat={(lr.sharedMaterial != null ? lr.sharedMaterial.name : "-")}");
            foreach (TrailRenderer tr in Object.FindObjectsOfType<TrailRenderer>())
                if (tr.enabled && tr.isVisible)
                    sb.AppendLine($"  {Path(tr.transform)} [TrailRenderer] colour={tr.startColor} mat={(tr.sharedMaterial != null ? tr.sharedMaterial.name : "-")}");

            sb.AppendLine("-- Cameras drawing to the screen --");
            foreach (Camera c in Camera.allCameras)
                if (c.targetTexture == null)
                    sb.AppendLine($"  {Path(c.transform)} depth={c.depth} mask={c.cullingMask} near={c.nearClipPlane}");

            var csm = SceneSingleton<CameraStateManager>.i;
            Camera main = csm != null ? csm.mainCamera : Camera.main;
            if (main != null)
            {
                sb.AppendLine("-- Visible meshes within 5 m of the main camera --");
                Vector3 p = main.transform.position;
                foreach (Renderer r in Object.FindObjectsOfType<Renderer>())
                {
                    if (!r.enabled || !r.isVisible || r.GetType().Name == "ParticleSystemRenderer") continue;
                    if (r.bounds.SqrDistance(p) > 25f) continue;
                    sb.AppendLine($"  {Path(r.transform)} [{r.GetType().Name}] mat={(r.sharedMaterial != null ? r.sharedMaterial.name : "-")} layer={LayerMask.LayerToName(r.gameObject.layer)}");
                }
                sb.AppendLine("-- Children of the main camera --");
                foreach (Transform t in main.GetComponentsInChildren<Transform>(true))
                    if (t != main.transform) sb.AppendLine($"  {Path(t)} active={t.gameObject.activeInHierarchy}");
            }
            Plugin.Log.LogInfo(sb.ToString());
        }

        private static string Path(Transform t)
        {
            string p = t.name;
            for (int i = 0; i < 5 && t.parent != null; i++) { t = t.parent; p = t.name + "/" + p; }
            return p;
        }
    }
}
