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
            DrawPowder();

            SetStep(Step.Weigh, $"WEIGH: scoop {m_Settings.TargetGrams:0} g onto the scale, gently. Click the pan when done.");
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
                        else if (m_ScoopGrams > 0f && m_PourSpeed > s.PowderSpillSpeed * Precision)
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
                        SetStep(Step.Tip, "POUR: click the scale pan.");
                    }
                    else if (!m_HoldingScoop && !enough && pressed && hit == m_Pan)
                        m_Instruction.text = "WEIGH: that's barely a snack. Scoop more.";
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
                        SetStep(Step.HeatSeal, "SEAL: drag along the top of the bag.");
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
                        SetStep(Step.BagLabel, "LABEL: click when it's straight.");
                    }
                    break;
                }
                case Step.BagLabel:
                {
                    var angle = AlignmentAngle(s);
                    m_LabelTool.localRotation = Quaternion.Euler(0f, 0f, angle);
                    if (pressed)
                    {
                        m_PowderPack.LabelError = PackingRules.WobbleError(angle, s);
                        m_LabelTool.localPosition = k_BagPos + new Vector3(0f, k_BagH * 0.45f, -k_BagD * 0.5f - 0.002f);
                        GameAudio.PlayLocal(SoundId.UiClick);
                        var score = PackingRules.PowderScore(m_PowderPack, s, Precision);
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
            var near = Mathf.Abs(m_ScaleGrams - m_Settings.TargetGrams) <= m_Settings.GramsTolerance * Precision;
            m_ScaleReadout.text = $"{grams} g";
            m_ScaleReadout.color = near ? new Color(0.4f, 1f, 0.4f) : m_ScaleGrams > m_Settings.TargetGrams ? new Color(1f, 0.45f, 0.35f) : Color.white;
            var size = Mathf.Clamp01(m_ScaleGrams / Mathf.Max(1f, m_Settings.TargetGrams * 1.3f));
            m_Mound.localScale = new Vector3(0.85f * size, 6f * size, 0.85f * size);
        }

        void BuildBagSeal()
        {
            m_SealDots.Clear();
            m_BagSeal = Prop(PrimitiveType.Cube, "Seal", m_Bag, new Vector3(0f, k_BagH + 0.006f, 0f), new Vector3(k_BagW * 1.04f, 0.012f, k_BagD * 0.9f), null, true);
            Dress(m_BagSeal, sealModel);
            for (var i = 0; i < m_SealSegments.Length; i++)
            {
                var x = (i + 0.5f) / m_SealSegments.Length - 0.5f;
                var dot = Pivot("Sealed", m_Bag, new Vector3(x * k_BagW, k_BagH + 0.0125f, 0f));
                var crimp = Instantiate(crimpModel, dot, false);
                crimp.gameObject.SetActive(true);
                dot.gameObject.SetActive(false);
                m_SealDots.Add(dot);
            }
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
