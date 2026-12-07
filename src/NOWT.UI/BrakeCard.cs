using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NOWT.UI
{
    /// <summary>
    /// Style C brake indicator (design artboard CBrake): an amber brake icon with no frame,
    /// under the throttle bar. Brake symbol (circle between two arcs) with "!" and BRAKE while the brake is
    /// held, "P" and PARK when stopped with the throttle under 10% (the game's parking brake, which
    /// LandingGear applies automatically). Only with the gear down, same as the game's brake icon
    /// on GearIndicator, which GameHudHider hides.
    /// </summary>
    internal class BrakeCard
    {
        private const float W = 72, H = 72;
        private readonly SlantCard card;
        private readonly TextMeshProUGUI glyph, label;

        public BrakeCard(Transform parent)
        {
            card = Ui.Slant(parent, "Brake", Color.clear, Color.clear, 0f); // no frame (design 2026-12-04): icon only
            card.Slant = 0f; // square card (user asked for no tilt on gear / nozzle / brake)
            Ui.Place(card.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -699), new Vector2(W, H)); // design: left 0, top 687 (+ icon inset)
            RectTransform rt = card.rectTransform;

            // Symbol centred in the (invisible) 72x72 box.
            Vector2 c = new Vector2(W / 2f, -H / 2f);
            Image ring = Ui.Image(rt, "Ring", Ui.Amber);
            ring.sprite = Ui.Ring;
            AddShadow(ring);
            Ui.Place(ring.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), c, new Vector2(24, 24));
            for (int side = 0; side < 2; side++)
            {
                // Quarter-ish arcs either side: a radial-filled ring, turned so the arc is centred on 9 / 3 o'clock.
                Image arc = Ui.Image(rt, side == 0 ? "ArcL" : "ArcR", Ui.Amber);
                arc.sprite = Ui.Ring;
                AddShadow(arc);
                arc.type = Image.Type.Filled;
                arc.fillMethod = Image.FillMethod.Radial360;
                arc.fillOrigin = side == 0 ? (int)Image.Origin360.Left : (int)Image.Origin360.Right;
                arc.fillClockwise = true;
                arc.fillAmount = 100f / 360f;
                Ui.Place(arc.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), c, new Vector2(36, 36));
                arc.rectTransform.localEulerAngles = new Vector3(0, 0, 50f);
            }
            glyph = Ui.Label(rt, "Glyph", 16, Ui.Amber, TextAlignmentOptions.Center, bold: true);
            Ui.Place(glyph.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 0.5f), c, new Vector2(20, 20));
            Ui.DropShadow(glyph);

            label = Ui.Label(rt, "Label", 10, Ui.Amber, TextAlignmentOptions.Top, bold: true);
            label.characterSpacing = 14;
            Ui.Place(label.rectTransform, new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(W / 2f, -50), new Vector2(W, 14));
            label.gameObject.SetActive(false); // icon only, no BRAKE / PARK word
            card.gameObject.SetActive(false);
        }

        private static void AddShadow(Image img)
        {
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
            sh.effectDistance = new Vector2(0f, -1.5f);
        }

        public void Update(Aircraft ac)
        {
            ControlInputs inputs = ac.GetInputs();
            bool gearDown = ac.gearState == LandingGear.GearState.LockedExtended;
            bool park = gearDown && inputs != null && ac.speed < 1f && inputs.throttle < 0.1f;
            bool brake = gearDown && inputs != null && inputs.brake > 0.02f;
            bool show = park || brake;
            if (card.gameObject.activeSelf != show) card.gameObject.SetActive(show);
            if (!show) return;
            bool p = park && !brake;
            Ui.SetText(glyph, p ? "P" : "!");
            Ui.SetText(label, p ? "PARK" : "BRAKE");
        }
    }
}
