using System.Collections.Generic;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// Ministry Form 7B: pick which photo of a crew member to post in a snitch box. Built in code inside the offer panel's document.
    /// The host decides whether the tip counts.
    /// </summary>
    public sealed class SnitchReportView
    {
        const string k_Hidden = "hidden";
        const float k_Reach = 5f;

        readonly VisualElement m_Panel, m_Names;
        readonly Label m_Info;
        readonly List<Texture2D> m_Textures = new();
        int m_Box = -1;

        public bool IsOpen => PanelState.IsOpenBy(this);

        public SnitchReportView(VisualElement root)
        {
            m_Panel = new VisualElement();
            m_Panel.AddToClassList("menu-backdrop");
            m_Panel.AddToClassList("offer-backdrop");
            m_Panel.AddToClassList(k_Hidden);
            var box = new VisualElement();
            box.AddToClassList("offer");
            m_Panel.Add(box);
            box.Add(Text("MINISTRY FORM 7B", "offer-title"));
            box.Add(Text("ATTACH ONE (1) PHOTOGRAPH OF A FRIEND NEAR AN EGG", "offer-heading"));
            m_Names = new VisualElement();
            m_Names.AddToClassList("report-photos");
            box.Add(m_Names);
            m_Info = Text(string.Empty, "offer-info");
            box.Add(m_Info);
            var actions = new VisualElement();
            actions.AddToClassList("offer-row");
            actions.AddToClassList("offer-actions");
            var cancel = new Button(Close) { text = "I'M NOT A RAT (Esc)" };
            cancel.AddToClassList("game-button");
            cancel.AddToClassList("game-button--secondary");
            actions.Add(cancel);
            box.Add(actions);
            root.Add(m_Panel);
        }

        static Label Text(string text, string cls)
        {
            var label = new Label(text);
            label.AddToClassList(cls);
            return label;
        }

        public void Open(int box)
        {
            var sales = SalesDirector.Instance;
            if (sales == null || !sales.CanReportFriendAt(box) || PanelState.IsOpen || !PanelState.TryOpen(this))
                return;
            m_Box = box;
            ClearPhotos();
            m_Names.Add(Text("Looking through your photos…", "offer-info"));
            var s = sales.Snitch;
            m_Info.text = $"Your heat -{s.FriendRelief:0}, theirs +{s.FriendHeat:0}, once the Ministry has read it. One friend a day.\n"
                + "They get a warning, without your name. If they smash the box in time, the photo is lost and they'll recognise your handwriting on the back.";
            m_Panel.RemoveFromClassList(k_Hidden);
            SalesDirector.MyPhotosArrived += ShowPhotos;
            sales.RequestMyPhotos();
        }

        void ClearPhotos()
        {
            m_Names.Clear();
            foreach (var texture in m_Textures)
                if (texture) Object.Destroy(texture);
            m_Textures.Clear();
        }

        void ShowPhotos(IReadOnlyList<MyPhoto> photos)
        {
            SalesDirector.MyPhotosArrived -= ShowPhotos;
            if (!IsOpen)
                return;
            ClearPhotos();
            Button first = null;
            foreach (var photo in photos)
            {
                var player = HeatDirector.FindPlayer(photo.Subject);
                if (player == null)
                    continue;
                var id = photo.Subject;
                var button = new Button(() => Report(id));
                button.AddToClassList("report-photo");
                var picture = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleAndCrop };
                picture.AddToClassList("report-photo-image");
                var texture = PhoneController.LoadPicture(photo.Picture);
                if (texture != null)
                {
                    m_Textures.Add(texture);
                    picture.image = texture;
                }
                button.Add(picture);
                var name = Text(player.IsJailed ? $"{player.DisplayName} (in a cell)"
                    : $"{player.DisplayName}, {PhotoRules.Describe(photo.Act)}\n{SalesText.Clock(photo.TakenAt)}", "report-photo-name");
                name.pickingMode = PickingMode.Ignore;
                button.Add(name);
                button.SetEnabled(!player.IsJailed);
                m_Names.Add(button);
                if (first == null && !player.IsJailed)
                    first = button;
            }
            if (m_Names.childCount == 0)
                m_Names.Add(Text("You have no photos the Ministry would want. Catch a friend holding, making or selling protein with your phone's camera (V), then come back.", "offer-info"));
            first?.schedule.Execute(() => first.Focus()).StartingIn(20);
        }

        void Report(ulong target)
        {
            var box = m_Box;
            Close();
            SalesDirector.Instance?.RequestReportFriend(box, target);
        }

        public void Close()
        {
            SalesDirector.MyPhotosArrived -= ShowPhotos;
            ClearPhotos();
            m_Panel.AddToClassList(k_Hidden);
            PanelState.Close(this);
        }

        /// <summary>Every frame: put it away when you walked off, got stopped, or the box is gone.</summary>
        public void Update()
        {
            if (!IsOpen)
                return;
            var sales = SalesDirector.Instance;
            var me = FirstPersonController.Local;
            if (sales == null || !sales.IsSpawned || me == null || PlayerHeat.Local == null || PlayerHeat.Local.IsBusy || !sales.CanReportFriendAt(m_Box)
                || Vector3.Distance(me.transform.position, sales.BoxSiteAt(m_Box).Position) > k_Reach)
                Close();
        }
    }
}
