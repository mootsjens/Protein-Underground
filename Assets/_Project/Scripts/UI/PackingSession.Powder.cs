using ProteinUnderground.Audio;
using ProteinUnderground.Law;
using UnityEngine;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The powder minigame (whey into kale smoothie bags): scoop whey from the tub and hold the scoop over the scale to
    /// pour until it reads the target weight, tip the scale pan into the bag, heat-seal the top by dragging along it and
    /// stick the label on straight. Moving a full scoop too fast spills powder: it costs quality, and a big spill leaves
    /// the packer dusty (the host decides).
    /// </summary>
    public partial class PackingSession
    {
        static readonly Vector3 k_TubPos = new Vector3(-0.2f, 0f, 0.02f);
        static readonly Vector3 k_ScalePos = new Vector3(0f, 0f, 0f);
        static readonly Vector3 k_BagPos = new Vector3(0.19f, 0f, 0.02f);
        static readonly Vector3 k_ScoopHome = new Vector3(-0.11f, 0.012f, -0.09f);
        const float k_BagW = 0.1f, k_BagH = 0.16f, k_BagD = 0.05f;
        const float k_PanHeight = 0.03f;

        Transform m_Scoop, m_ScoopPowder, m_Pan, m_Mound, m_SpillPile, m_Bag, m_BagFill, m_BagSeal, m_PowderStream;
        TextMesh m_ScaleReadout;
        bool m_HoldingScoop;
        float m_ScoopGrams, m_ScaleGrams;
        bool m_WarnedSpill;
        // How fast the scoop itself moves on the bench (metres per second, smoothed over about a twentieth of a second):
        // measured in the world, not on screen, so the close camera and a jittery mouse frame never spill on their own.
        float m_PourSpeed;
        Vector3 m_LastScoopPos;
        PowderPack m_PowderPack;

        void BuildPowder()
        {
            m_PowderPack = default;
            m_ScoopGrams = m_ScaleGrams = 0f;
            m_HoldingScoop = false;
            m_WarnedSpill = false;
            m_PourSpeed = 0f;
            m_SealSegments = new bool[6];
            var powder = m_Powder != null ? m_Powder : m_Tofu;
            var bag = m_KaleBag != null ? m_KaleBag : m_TofuBox;

            // The whey tub (left), open, full of powder.
            var tub = Pivot("WheyTub", null, k_TubPos);
            Prop(PrimitiveType.Cylinder, "Tub", tub, new Vector3(0f, 0.06f, 0f), new Vector3(0.1f, 0.06f, 0.1f), m_Ink, false);
            Prop(PrimitiveType.Cylinder, "Powder", tub, new Vector3(0f, 0.115f, 0f), new Vector3(0.09f, 0.006f, 0.09f), powder, false);
            Text(tub, Powder.BlendDirector.IsHomemade(m_Cover.Product) ? "HOME\nMADE" : "WHEY\n(SHH)", new Vector3(0f, 0.06f, -0.052f), 0.0028f, new Color(1f, 0.85f, 0.3f), false);

            // The scoop (pickable), resting in front of the tub.
            m_Scoop = Prop(PrimitiveType.Cylinder, "Scoop", null, k_ScoopHome, new Vector3(0.045f, 0.012f, 0.045f), m_Carton, true);
            Prop(PrimitiveType.Cube, "Handle", m_Scoop, new Vector3(0f, 0f, -0.9f), new Vector3(0.25f, 0.6f, 1.2f), m_Carton, false);
            m_ScoopPowder = Prop(PrimitiveType.Cylinder, "ScoopPowder", m_Scoop, new Vector3(0f, 0.9f, 0f), new Vector3(0.85f, 0.4f, 0.85f), powder, false);
            m_ScoopPowder.gameObject.SetActive(false);

            // The scale (middle) with a pan and a readout facing the camera.
            Prop(PrimitiveType.Cube, "ScaleBase", null, k_ScalePos + new Vector3(0f, 0.012f, 0f), new Vector3(0.13f, 0.024f, 0.12f), m_Ink, false);
            m_Pan = Prop(PrimitiveType.Cylinder, "Pan", null, k_ScalePos + new Vector3(0f, k_PanHeight, 0f), new Vector3(0.11f, 0.004f, 0.11f), m_Carton, true);
            m_Mound = Prop(PrimitiveType.Sphere, "Mound", m_Pan, new Vector3(0f, 0.5f, 0f), Vector3.zero, powder, false);
            var display = Pivot("Readout", null, k_ScalePos + new Vector3(0f, 0.012f, -0.061f));
            m_ScaleReadout = Text(display, "0 g", new Vector3(0f, 0f, -0.001f), 0.0024f, new Color(0.4f, 1f, 0.4f), false);
            Text(Pivot("Target", null, k_ScalePos + new Vector3(0f, 0.09f, 0.03f)), $"TARGET {m_Settings.TargetGrams:0} g",
                Vector3.zero, 0.0024f, new Color(1f, 0.92f, 0.6f), false);

            // The kale smoothie bag (right), open at the top.
            m_Bag = Pivot("KaleBag", null, k_BagPos);
            Prop(PrimitiveType.Cube, "Bag", m_Bag, new Vector3(0f, k_BagH * 0.5f, 0f), new Vector3(k_BagW, k_BagH, k_BagD), bag, false);
            m_BagFill = Prop(PrimitiveType.Cube, "Fill", m_Bag, new Vector3(0f, 0.001f, 0f), new Vector3(k_BagW * 0.9f, 0.001f, k_BagD * 0.8f), powder, false);
            m_BagFill.gameObject.SetActive(false);

            m_SpillPile = Prop(PrimitiveType.Sphere, "Spilled", null, new Vector3(-0.07f, 0f, -0.07f), Vector3.zero, powder, false);
            m_PowderStream = Prop(PrimitiveType.Cylinder, "Stream", null, Vector3.zero, new Vector3(0.01f, 0.02f, 0.01f), powder, false);
            m_PowderStream.gameObject.SetActive(false);

            m_LabelTool = Pivot("Label", null, k_BagPos + new Vector3(0f, k_BagH * 0.45f, -k_BagD * 0.5f - 0.04f));
            Prop(PrimitiveType.Cube, "Card", m_LabelTool, Vector3.zero, new Vector3(0.085f, 0.05f, 0.002f), m_Label, false);
            Text(m_LabelTool, "KALE\nSMOOTHIE", new Vector3(0f, 0f, -0.0015f), 0.0022f, new Color(0.15f, 0.42f, 0.15f), false);
            m_LabelTool.gameObject.SetActive(false);

            SetStep(Step.Weigh, $"WEIGH: grab the scoop, dip it in the tub, hold it over the scale to pour, let go to stop. Aim for {m_Settings.TargetGrams:0} g. " +
                                "Move gently or you'll wear it! Click the pan (or Space / Y) when done.");
            UpdateReadout();
        }

        void UpdatePowder(bool pressed, bool held, bool released, Transform hit)
        {
            var s = m_Settings;
            switch (m_Step)
            {
                case Step.Weigh:
                {
                    if (pressed && hit == m_Scoop)
                    {
                        m_HoldingScoop = true;
                        Grab(m_Scoop);
                        m_LastScoopPos = m_Scoop.localPosition;
                        m_PourSpeed = 0f;
                    }
                    var pouring = false;
                    if (m_HoldingScoop && held)
                    {
                        var target = BenchPoint(0.1f);
                        m_Scoop.localPosition = Vector3.Lerp(m_Scoop.localPosition, target, Time.deltaTime * 20f);
                        var at = m_Scoop.localPosition;
                        var scoopSpeed = Time.deltaTime > 0f ? (at - m_LastScoopPos).magnitude / Time.deltaTime : 0f;
                        m_PourSpeed = Mathf.Lerp(m_PourSpeed, scoopSpeed, 1f - Mathf.Exp(-Time.deltaTime * 20f));
                        m_LastScoopPos = at;
                        if (Flat(at - k_TubPos) < 0.06f && m_ScoopGrams < s.ScoopGrams)
                        {
                            if (m_ScoopGrams <= 0f)
                                GameAudio.PlayLocal(SoundId.UiClick);
                            m_ScoopGrams = s.ScoopGrams;
                            m_PourSpeed = 0f; // a fresh scoop: the dash back to the tub with an empty one does not count
                        }
                        var overPan = Flat(at - k_ScalePos) < 0.055f;
                        if (overPan && m_ScoopGrams > 0f)
                        {
                            var flow = Mathf.Min(m_ScoopGrams, s.PowderPourRate * Time.deltaTime);
                            m_ScoopGrams -= flow;
                            m_ScaleGrams += flow;
                            pouring = true;
                        }
                        else if (m_ScoopGrams > 0f && m_PourSpeed > s.PowderSpillSpeed * m_Practice)
                        {
                            var spill = Mathf.Min(m_ScoopGrams, 260f * Time.deltaTime);
                            m_ScoopGrams -= spill;
                            m_PowderPack.Spilled += spill;
                            if (!m_WarnedSpill)
                            {
                                m_WarnedSpill = true;
                                Flash("Easy! Powder everywhere. You're wearing some of it now.");
                                GameAudio.PlayLocal(SoundId.DealFailed);
                            }
                        }
                        m_Scoop.localRotation = Quaternion.Slerp(m_Scoop.localRotation, Quaternion.Euler(0f, 0f, pouring ? 70f : 0f), Time.deltaTime * 12f);
                    }
                    if (released && m_HoldingScoop)
                    {
                        m_HoldingScoop = false;
                        m_Carried = null;
                        m_ScoopGrams = 0f; // whatever is left goes back in the tub
                    }
                    if (!m_HoldingScoop)
                    {
                        m_Scoop.localPosition = Vector3.Lerp(m_Scoop.localPosition, k_ScoopHome, Time.deltaTime * 10f);
                        m_Scoop.localRotation = Quaternion.Slerp(m_Scoop.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                    }
                    m_ScoopPowder.gameObject.SetActive(m_ScoopGrams > 0.5f);
                    m_PowderStream.gameObject.SetActive(pouring);
                    if (pouring)
                    {
                        var from = m_Scoop.position;
                        var to = m_Pan.position;
                        m_PowderStream.position = (from + to) * 0.5f;
                        m_PowderStream.up = (from - to).normalized;
                        var scale = m_PowderStream.localScale;
                        scale.y = Vector3.Distance(from, to) * 0.5f / m_Root.lossyScale.y;
                        m_PowderStream.localScale = scale;
                    }
                    UpdateReadout();

                    var enough = m_ScaleGrams >= s.TargetGrams * 0.3f;
                    if (!m_HoldingScoop && enough && ((pressed && hit == m_Pan) || SkipPressed()))
                    {
                        GameAudio.PlayLocal(SoundId.UiClick);
                        SetStep(Step.Tip, "POUR: click the scale pan to tip the powder into the bag.");
                    }
                    else if (!m_HoldingScoop && !enough && pressed && hit == m_Pan)
                        m_Instruction.text = "WEIGH: that's barely a snack. Scoop some more onto the scale.";
                    break;
                }
                case Step.Tip:
                    if (pressed && hit == m_Pan)
                    {
                        m_PowderPack.Grams = m_ScaleGrams;
                        m_Mound.localScale = Vector3.zero;
                        m_BagFill.gameObject.SetActive(true);
                        var h = Mathf.Clamp(k_BagH * 0.8f * m_ScaleGrams / Mathf.Max(1f, s.TargetGrams), 0.01f, k_BagH * 0.98f);
                        m_BagFill.localScale = new Vector3(k_BagW * 0.9f, h, k_BagD * 0.8f);
                        m_BagFill.localPosition = new Vector3(0f, h * 0.5f, 0f);
                        GameAudio.PlayLocal(SoundId.PackTape);
                        BuildBagSeal();
                        SetStep(Step.HeatSeal, "SEAL: hold and drag along the top of the bag to heat-seal it.");
                    }
                    break;
                case Step.HeatSeal:
                {
                    if (held && hit == m_BagSeal)
                    {
                        var local = m_BagSeal.InverseTransformPoint(HitPoint());
                        var segment = Mathf.Clamp(Mathf.FloorToInt((local.x + 0.5f) * m_SealSegments.Length), 0, m_SealSegments.Length - 1);
                        if (!m_SealSegments[segment])
                        {
                            m_SealSegments[segment] = true;
                            m_SealDots[segment].gameObject.SetActive(true);
                            GameAudio.PlayLocal(SoundId.UiClick);
                        }
                    }
                    var share = Share(m_SealSegments);
                    if (share >= 1f || (released && share >= 0.5f))
                    {
                        m_PowderPack.SealCoverage = share;
                        m_LabelTool.gameObject.SetActive(true);
                        SetStep(Step.BagLabel, "LABEL: click to stick the KALE SMOOTHIE label on when it's straight.");
                    }
                    break;
                }
                case Step.BagLabel:
                {
                    var angle = PackingRules.WobbleAngle(Time.time - m_StepStart, s) / m_Practice;
                    m_LabelTool.localRotation = Quaternion.Euler(0f, 0f, angle);
                    if (pressed)
                    {
                        m_PowderPack.LabelError = PackingRules.WobbleError(angle, s);
                        m_LabelTool.localPosition = k_BagPos + new Vector3(0f, k_BagH * 0.45f, -k_BagD * 0.5f - 0.002f);
                        GameAudio.PlayLocal(SoundId.UiClick);
                        var tolerance = s.GramsTolerance;
                        s.GramsTolerance = tolerance * m_Practice;
                        var score = PackingRules.PowderScore(m_PowderPack, s);
                        s.GramsTolerance = tolerance;
                        Send(score, false, m_PowderPack.Spilled);
                    }
                    break;
                }
            }

            // The spilled powder piles up on the bench.
            var r = m_PowderPack.Spilled > 0.5f ? Mathf.Min(0.12f, 0.02f + Mathf.Sqrt(m_PowderPack.Spilled) * 0.012f) : 0f;
            m_SpillPile.localScale = new Vector3(r, r * 0.25f, r);
        }

        void UpdateReadout()
        {
            if (m_ScaleReadout == null)
                return;
            var grams = Mathf.RoundToInt(m_ScaleGrams);
            var near = Mathf.Abs(m_ScaleGrams - m_Settings.TargetGrams) <= m_Settings.GramsTolerance * m_Practice;
            m_ScaleReadout.text = $"{grams} g";
            m_ScaleReadout.color = near ? new Color(0.4f, 1f, 0.4f) : m_ScaleGrams > m_Settings.TargetGrams ? new Color(1f, 0.45f, 0.35f) : Color.white;
            var size = Mathf.Clamp01(m_ScaleGrams / Mathf.Max(1f, m_Settings.TargetGrams * 1.3f));
            m_Mound.localScale = new Vector3(0.85f * size, 6f * size, 0.85f * size);
        }

        void BuildBagSeal()
        {
            m_SealDots.Clear();
            m_BagSeal = Prop(PrimitiveType.Cube, "Seal", m_Bag, new Vector3(0f, k_BagH + 0.006f, 0f), new Vector3(k_BagW * 1.04f, 0.012f, k_BagD * 0.9f), m_Carton, true);
            for (var i = 0; i < m_SealSegments.Length; i++)
            {
                var x = (i + 0.5f) / m_SealSegments.Length - 0.5f;
                var dot = Prop(PrimitiveType.Cube, "Sealed", m_Bag, new Vector3(x * k_BagW, k_BagH + 0.0125f, 0f),
                    new Vector3(k_BagW / m_SealSegments.Length * 0.85f, 0.002f, k_BagD * 0.85f), m_Ink, false);
                dot.gameObject.SetActive(false);
                m_SealDots.Add(dot);
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
