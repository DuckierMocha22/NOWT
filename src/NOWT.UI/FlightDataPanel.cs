using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;

namespace NOWT.UI
{
    /// <summary>
    /// Style C flight data, top-left: two straight 156x48 cards with speed and altitude (value and unit,
    /// no title) over four 74x32 cards whose dim tag names the value: "M 0.54", "3.7 G's", "3.6 AoA",
    /// "FL 50%". A small card's top edge and value turn amber/orange at warning limits.
    /// Speed and altitude use the game's unit settings.
    /// In a helicopter (heli HUD on) altitude, Mach and G go: speed alone on top, AoA and fuel as one row
    /// under it, the same width (design "Full Hud Heli"; the centre altimeter shows altitude).
    /// Funds (design artboard CFunds): a third big card after altitude (after speed in a helicopter) with the
    /// player's money in the game's format ("$12.40m"), and under it for a few seconds the last change,
    /// green for money in, orange for money out.
    /// </summary>
    internal class FlightDataPanel
    {
        private static readonly Regex NumUnit = new Regex(@"^\s*([-+]?[\d.,]+)\s*(.*)$");
        private static readonly string Dim = Ui.Hex(Ui.CDim);
        private const float BigW = 156, BigH = 48, SmallW = 74, SmallH = 32, Gap = 8;
        private static readonly string[] Pre = { "M", "", "", "FL" };
        private static readonly string[] Post = { "", "G's", "AoA", "" };

        private readonly TextMeshProUGUI spd, alt;
        private readonly SlantCard altCard;
        private bool heliLayout;
        private readonly SlantCard[] smallCard = new SlantCard[4];
        private readonly TextMeshProUGUI[] smallVal = new TextMeshProUGUI[4];
        private float lastFuelRead = -10f, fuel;

        private const float DeltaShow = 4f, DeltaFade = 1f;
        private readonly SlantCard fundsCard, deltaCard;
        private readonly TextMeshProUGUI funds, delta;
        private readonly CanvasGroup deltaGroup;
        private float lastFunds = float.NaN, deltaSum, deltaAt = -100f;

        public FlightDataPanel(Transform parent)
        {
            RectTransform root = Ui.Place(Ui.Rect("FlightData", parent), new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -32), new Vector2(3 * BigW + 2 * Gap, BigH + Gap + SmallH));

            spd = Big(root, "SPD", 0, out _);
            alt = Big(root, "ALT", BigW + Gap, out altCard);
            funds = Big(root, "Funds", 2 * (BigW + Gap), out fundsCard);

            deltaCard = Ui.Slant(root, "FundsChange", Ui.CCard, new Color(1, 1, 1, 0.14f), 0f);
            deltaCard.Slant = 0f;
            Ui.Place(deltaCard.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(2 * (BigW + Gap), -(BigH + Gap)), new Vector2(BigW, SmallH));
            delta = Ui.Label(deltaCard.rectTransform, "Value", 20, Ui.CText, TextAlignmentOptions.Center, bold: true);
            delta.overflowMode = TextOverflowModes.Overflow;
            Ui.Fill(delta.rectTransform, 3, 3, 3, 0);
            deltaGroup = deltaCard.gameObject.AddComponent<CanvasGroup>();
            deltaGroup.blocksRaycasts = false;
            deltaCard.gameObject.SetActive(false);

            for (int i = 0; i < 4; i++)
            {
                SlantCard c = Ui.Slant(root, "Card" + i, Ui.CCard, new Color(1, 1, 1, 0.14f), 0f);
                c.Slant = 0f;
                Ui.Place(c.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * (SmallW + Gap), -(BigH + Gap)), new Vector2(SmallW, SmallH));
                // value with its dim tag, centred: rich text so the tag can sit before or after
                smallVal[i] = Ui.Label(c.rectTransform, "Value", 20, Ui.CText, TextAlignmentOptions.Center, bold: true);
                smallVal[i].overflowMode = TextOverflowModes.Overflow;
                Ui.Fill(smallVal[i].rectTransform, 3, 3, 3, 0);
                smallCard[i] = c;
            }
        }

        private static TextMeshProUGUI Big(RectTransform root, string key, float x, out SlantCard c)
        {
            c = Ui.Slant(root, "Card" + key, Ui.CCardStrong, Ui.CEdge, 0f);
            c.Slant = 0f;
            Ui.Place(c.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, 0), new Vector2(BigW, BigH));
            var v = Ui.Label(c.rectTransform, "Value", 36, Ui.CText, TextAlignmentOptions.MidlineLeft, bold: true);
            Ui.Fill(v.rectTransform, 14, 3, 6, 0);
            return v;
        }

        private static string Split(string reading)
        {
            Match m = NumUnit.Match(reading ?? "");
            if (!m.Success) return reading ?? "";
            return $"{m.Groups[1].Value}<size=13><color={Dim}> {m.Groups[2].Value}</color></size>";
        }

        /// <summary>Heli: hide ALT, M and G; AoA + fuel move under the speed card.</summary>
        private void SetHeliLayout(bool heli)
        {
            if (heli == heliLayout) return;
            heliLayout = heli;
            altCard.gameObject.SetActive(!heli);
            smallCard[0].gameObject.SetActive(!heli);
            smallCard[1].gameObject.SetActive(!heli);
            for (int i = 2; i < 4; i++)
            {
                float x = heli ? (i - 2) * (SmallW + Gap) : i * (SmallW + Gap);
                smallCard[i].rectTransform.anchoredPosition = new Vector2(x, -(BigH + Gap));
            }
            float fx = (heli ? 1 : 2) * (BigW + Gap);
            fundsCard.rectTransform.anchoredPosition = new Vector2(fx, 0);
            deltaCard.rectTransform.anchoredPosition = new Vector2(fx, -(BigH + Gap));
        }

        /// <summary>
        /// "$12.40m" -> dim "$", the number big, the unit letter dim (as speed's km/h). The game's own
        /// money format (UnitConverter.ValueReading).
        /// </summary>
        private static string Money(float millions)
        {
            Match m = MoneyRx.Match(UnitConverter.ValueReading(millions));
            if (!m.Success) return UnitConverter.ValueReading(millions);
            string dollar = $"<size=20><color={Dim}>$</color></size>";
            string unit = m.Groups[2].Value.Length > 0 ? $"<size=13><color={Dim}> {m.Groups[2].Value}</color></size>" : "";
            return dollar + m.Groups[1].Value + unit;
        }
        private static readonly Regex MoneyRx = new Regex(@"^\$([-\d.,]+)\s*([a-zA-Z]*)$");

        private void UpdateFunds()
        {
            NuclearOption.Networking.Player player = null;
            bool on = Plugin.Cfg.HudFunds.Value && GameManager.GetLocalPlayer(out player) && player != null;
            if (fundsCard.gameObject.activeSelf != on) fundsCard.gameObject.SetActive(on);
            if (!on)
            {
                if (deltaCard.gameObject.activeSelf) deltaCard.gameObject.SetActive(false);
                lastFunds = float.NaN;
                return;
            }
            float now = player.Allocation;
            Ui.SetText(funds, Money(now));

            // Changes in quick succession (a rearm, several kills) add up into one tag.
            if (!float.IsNaN(lastFunds) && Mathf.Abs(now - lastFunds) > 1e-7f)
            {
                if (Time.time - deltaAt > DeltaShow) deltaSum = 0f;
                deltaSum += now - lastFunds;
                deltaAt = Time.time;
                Color c = deltaSum >= 0f ? Ui.Green : Ui.Orange;
                Ui.SetText(delta, (deltaSum >= 0f ? "+" : "-") + UnitConverter.ValueReading(Mathf.Abs(deltaSum)));
                delta.color = c;
                deltaCard.Edge = c;
            }
            lastFunds = now;

            float age = Time.time - deltaAt;
            bool show = age < DeltaShow;
            if (deltaCard.gameObject.activeSelf != show) deltaCard.gameObject.SetActive(show);
            if (show) deltaGroup.alpha = Mathf.Clamp01((DeltaShow - age) / DeltaFade);
        }

        public void Update(Aircraft ac)
        {
            SetHeliLayout(HeliHud.Active);
            Ui.SetText(spd, Split(UnitConverter.SpeedReading(ac.speed)));
            Ui.SetText(alt, Split(UnitConverter.AltitudeReading(ac.radarAlt)));
            UpdateFunds();

            float sos = LevelInfo.GetSpeedOfSound(ac.GlobalPosition().y);
            Set(0, sos > 1f ? (ac.speed / sos).ToString("F2") : "-", 0);

            float g = 1f;
            if (ac.pilots != null && ac.pilots.Length > 0 && ac.pilots[0] != null)
                g = Vector3.Dot(ac.pilots[0].GetAccel() + Vector3.up, ac.transform.up);
            Set(1, g.ToString("F1"), g > 9f || g < -3f ? 2 : g > 7f ? 1 : 0);

            float aoa = 0f;
            if (ac.cockpit != null && ac.cockpit.rb != null && ac.speed > 20f)
            {
                Vector3 v = ac.cockpit.transform.InverseTransformDirection(ac.cockpit.rb.velocity);
                aoa = Mathf.Atan2(v.y, v.z) * -Mathf.Rad2Deg;
            }
            Set(2, aoa.ToString("F1"), aoa > 20f ? 2 : aoa > 14f ? 1 : 0);

            if (Time.time - lastFuelRead > 0.5f) { lastFuelRead = Time.time; fuel = ac.GetFuelLevel(); }
            Set(3, Mathf.RoundToInt(fuel * 100f) + "%", fuel < 0.15f ? 2 : fuel < 0.3f ? 1 : 0);
        }

        /// <param name="state">0 normal, 1 warning (amber), 2 danger (orange)</param>
        private void Set(int i, string text, int state)
        {
            string tag = $"<size=13><color={Dim}>";
            string pre = Pre[i].Length > 0 ? $"{tag}{Pre[i]}</color></size> " : "";
            string post = Post[i].Length > 0 ? $" {tag}{Post[i]}</color></size>" : "";
            Ui.SetText(smallVal[i], pre + text + post);
            Color c = state == 2 ? Ui.Orange : state == 1 ? Ui.Amber : Ui.CText;
            smallVal[i].color = c;
            smallCard[i].Edge = state == 0 ? new Color(1, 1, 1, 0.14f) : c;
        }
    }
}
