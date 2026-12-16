using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using UnityEngine;

namespace ProteinUnderground.Progress
{
    /// <summary>
    /// Big Ron himself, holding court behind the lock-up (0.1.18). The crew starts with nothing: E on Ron takes his loan
    /// (the host checks and hands over the cash, <see cref="ProgressDirector.RequestTakeLoan"/>). After that he just has
    /// opinions; you pay him back at his envelope in the lock-up.
    /// </summary>
    public class BigRonNpc : MonoBehaviour, IInteractable
    {
        [Tooltip("What he says once the loan is out, while it's still owed. {owed}, {day}.")]
        [SerializeField] string[] m_OwedLines =
        {
            "\"${owed}, end of day {day}. The envelope's in the lock-up. I can count, kid.\"",
            "\"You look like a man with my money. Envelope. Lock-up. Day {day}.\"",
            "\"Still ${owed}. I'm not chasing you. Yet.\"",
        };
        [SerializeField] string[] m_PaidLines =
        {
            "\"Paid in full. Need anything, you know where the bins are.\"",
            "\"My favourite customer. Don't tell the others.\"",
        };
        [Tooltip("Turns slowly towards the nearest player within this range.")]
        [SerializeField] float m_LookRange = 8f;

        int m_Line;

        public bool CanInteract => ProgressDirector.Instance != null && ProgressDirector.Instance.IsSpawned;

        public string InteractionText
        {
            get
            {
                var director = ProgressDirector.Instance;
                if (director == null || director.Settings == null)
                    return "Big Ron";
                if (!director.LoanTaken)
                    return "Big Ron  ·  Ask for a loan";
                if (director.SteroidStep == SteroidStep.ReadBook)
                    return "Big Ron  ·  Ask about steroids";
                return director.LoanPaidOff || director.LoanOwed <= 0
                    ? "Big Ron  ·  Chat"
                    : "Big Ron  ·  Chat";
            }
        }

        public void Interact()
        {
            var director = ProgressDirector.Instance;
            if (director == null)
                return;
            if (!director.LoanTaken)
            {
                director.RequestTakeLoan();
                return;
            }
            if (director.SteroidStep == SteroidStep.ReadBook)
            {
                // Ron's answer comes back as a text to the whole crew.
                UI.PhoneController.Toast("Big Ron", "\"Steroids? Sit down, kid. Check your phone, this is a long one.\"", false);
                director.RequestAskRonAboutSteroids();
                return;
            }
            var lines = director.LoanPaidOff || director.LoanOwed <= 0 ? m_PaidLines : m_OwedLines;
            if (lines.Length == 0)
                return;
            var line = lines[m_Line++ % lines.Length].Replace("{owed}", director.LoanOwed.ToString()).Replace("{day}", director.LoanDueDay.ToString());
            UI.PhoneController.Toast("Big Ron", line, false);
        }

        void Update()
        {
            var local = Player.FirstPersonController.Local;
            if (local == null)
                return;
            var to = local.transform.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > m_LookRange * m_LookRange || to.sqrMagnitude < 0.01f)
                return;
            var want = Quaternion.LookRotation(to);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, 90f * Time.deltaTime);
        }
    }
}
