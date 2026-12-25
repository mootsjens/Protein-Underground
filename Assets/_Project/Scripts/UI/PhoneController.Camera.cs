using System.Collections.Generic;
using ProteinUnderground.Law;
using ProteinUnderground.Player;
using ProteinUnderground.Sales;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProteinUnderground.UI
{
    /// <summary>
    /// The phone's camera. Not a panel: you keep walking and looking around while it's up. Press the shutter with a crew member
    /// in the frame, and if the host agrees they were up to something, the photo stays on the phone for the snitch box. Also
    /// shows photos that turn up elsewhere (out of a smashed box, or on the Ministry's desk).
    /// </summary>
    public partial class PhoneController
    {
        const float k_FrameShare = 0.56f; // of the screen's height
        const float k_ShutterSeconds = 0.8f;
        const float k_PrintSeconds = 6f;

        struct Print
        {
            public string Caption;
            public byte[] Picture;
        }

        static readonly Queue<Print> s_Prints = new();
        static int s_CameraClosedFrame = -1;

        InputAction m_CameraAction, m_ShutterAction, m_CameraBackAction;
        VisualElement m_Viewfinder, m_ViewFrame, m_FlashOverlay, m_Print;
        Image m_PrintImage;
        Label m_ViewSubject, m_PrintCaption, m_ViewfinderHint;
        Texture2D m_PrintTexture;
        float m_PrintUntil, m_NextShot;
        int m_CameraOpenedFrame;
        byte[] m_LastPicture;
        string m_LastSubject = string.Empty;

        /// <summary>The local player is holding their phone up as a camera.</summary>
        public static bool CameraUp { get; private set; }

        /// <summary>Esc puts the camera away before it can pause.</summary>
        internal static bool CameraBlocksPause => CameraUp || s_CameraClosedFrame == Time.frameCount;

        /// <summary>Shows a photo on the HUD for a few seconds, after any others waiting.</summary>
        public static void ShowPhoto(string caption, byte[] picture)
        {
            if (picture != null && picture.Length > 0)
                s_Prints.Enqueue(new Print { Caption = caption, Picture = picture });
        }

        // ---------------------------------------------------------------- set up

        void BuildCamera(VisualElement root)
        {
            m_Viewfinder?.RemoveFromHierarchy();
            m_Print?.RemoveFromHierarchy();

            m_Viewfinder = Block("viewfinder", k_Hidden);
            m_ViewFrame = Block("viewfinder-frame");
            foreach (var corner in new[] { "tl", "tr", "bl", "br" })
                m_ViewFrame.Add(Block("viewfinder-corner", "viewfinder-corner--" + corner));
            m_FlashOverlay = Block("viewfinder-flash", k_Hidden);
            m_ViewFrame.Add(m_FlashOverlay);
            m_ViewSubject = Words("viewfinder-subject");
            m_ViewFrame.Add(m_ViewSubject);
            m_Viewfinder.Add(m_ViewFrame);
            m_ViewfinderHint = Words("viewfinder-hint");
            m_Viewfinder.Add(m_ViewfinderHint);
            m_Hud.Add(m_Viewfinder);

            m_Print = Block("photo-print", k_Hidden);
            m_PrintImage = new Image { pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleAndCrop };
            m_PrintImage.AddToClassList("photo-print-image");
            m_Print.Add(m_PrintImage);
            m_PrintCaption = Words("photo-print-caption");
            m_Print.Add(m_PrintCaption);
            m_Hud.Add(m_Print);

            m_CameraAction = KeyBinds.Button("PhoneCamera", GameKey.Camera);
            m_CameraAction.AddBinding("<Gamepad>/dpad/down");
            m_CameraAction.performed += OnCameraPerformed;
            m_CameraAction.Enable();
            m_ShutterAction = new InputAction("Shutter", InputActionType.Button, "<Mouse>/leftButton");
            m_ShutterAction.AddBinding("<Gamepad>/rightTrigger");
            m_ShutterAction.performed += OnShutterPerformed;
            m_ShutterAction.Enable();
            m_CameraBackAction = new InputAction("CameraBack", InputActionType.Button, "<Keyboard>/escape");
            m_CameraBackAction.performed += OnCameraBackPerformed;
            m_CameraBackAction.Enable();
            SalesDirector.PhotoAnswered += OnPhotoAnswered;
        }

        void DisposeCamera()
        {
            ClearCamera();
            SalesDirector.PhotoAnswered -= OnPhotoAnswered;
            DisposeAction(ref m_CameraAction, OnCameraPerformed);
            DisposeAction(ref m_ShutterAction, OnShutterPerformed);
            DisposeAction(ref m_CameraBackAction, OnCameraBackPerformed);
        }

        void ClearCamera()
        {
            CloseCamera();
            s_Prints.Clear();
            m_PrintUntil = 0f;
            SetVisible(m_Print, false);
            if (m_PrintTexture) Destroy(m_PrintTexture);
            m_PrintTexture = null;
            m_LastPicture = null;
        }

        static VisualElement Block(params string[] classes)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (var c in classes)
                element.AddToClassList(c);
            return element;
        }

        static Label Words(string cls)
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            label.AddToClassList(cls);
            return label;
        }

        // ---------------------------------------------------------------- up and down

        static bool CanHoldCamera
        {
            get
            {
                var me = FirstPersonController.Local;
                var law = PlayerHeat.Local;
                return me != null && !me.Riding && !me.KnockedDown && !me.Emoting && !PanelState.IsOpen && !Base.FurnitureMover.Active
                       && !FirstPersonController.InputBlocked && !FirstPersonController.SearchLocked && !FirstPersonController.TrainingLocked
                       && (law == null || !law.IsBusy);
            }
        }

        void OpenCamera()
        {
            Close(); // when it's opened from the phone's home screen
            if (m_Director == null || CameraUp || !CanHoldCamera)
                return;
            CameraUp = true;
            m_CameraOpenedFrame = Time.frameCount;
            m_ViewfinderHint.text = $"Click / RT: take the photo     {KeyBinds.Label(GameKey.Camera)} / D-pad down: put it away";
            SetVisible(m_Viewfinder, true);
        }

        void CloseCamera()
        {
            if (!CameraUp)
                return;
            CameraUp = false;
            s_CameraClosedFrame = Time.frameCount;
            SetVisible(m_Viewfinder, false);
        }

        void OnCameraPerformed(InputAction.CallbackContext context)
        {
            if (CameraUp)
                CloseCamera();
            else if (!PanelState.IsOpen)
                OpenCamera();
        }

        void OnCameraBackPerformed(InputAction.CallbackContext context) => CloseCamera();

        // ---------------------------------------------------------------- every frame

        void UpdateCamera(SalesDirector director)
        {
            UpdatePrint();
            if (!CameraUp)
                return;
            if (!CanHoldCamera)
            {
                CloseCamera();
                return;
            }
            var height = m_Hud.layout.height * k_FrameShare;
            if (height > 0f)
            {
                m_ViewFrame.style.height = height;
                m_ViewFrame.style.width = height * World.PhotoCamera.Width / World.PhotoCamera.Height;
            }
            SetVisible(m_FlashOverlay, Time.unscaledTime < m_NextShot - k_ShutterSeconds + 0.09f);
            var subject = InFrame(director);
            m_ViewFrame.EnableInClassList("viewfinder-frame--subject", subject != null);
            m_ViewSubject.text = subject == null ? "No friends in the picture"
                : SalesDirector.HoldsProtein(subject) ? $"{subject.DisplayName}, holding protein"
                : subject.DisplayName;
        }

        /// <summary>The crew member nearest the middle of the frame that the lens has a clear view of.</summary>
        static PlayerHeat InFrame(SalesDirector director)
        {
            var camera = Camera.main;
            if (camera == null)
                return null;
            PlayerHeat best = null;
            var bestOffset = float.MaxValue;
            var halfHeight = k_FrameShare * 0.5f;
            var halfWidth = halfHeight * World.PhotoCamera.Width / World.PhotoCamera.Height / camera.aspect;
            foreach (var player in PlayerHeat.All)
            {
                if (player == null || player == PlayerHeat.Local)
                    continue;
                var at = camera.WorldToViewportPoint(player.transform.position + Vector3.up * 1.1f);
                var offset = new Vector2((at.x - 0.5f) / halfWidth, (at.y - 0.5f) / halfHeight);
                var away = Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y));
                if (at.z <= 0f || away > 1f || away >= bestOffset || !SalesDirector.HasView(camera.transform.position, player, director.Snitch.PhotoRange))
                    continue;
                best = player;
                bestOffset = away;
            }
            return best;
        }

        void OnShutterPerformed(InputAction.CallbackContext context)
        {
            if (!CameraUp || m_Director == null || Time.frameCount == m_CameraOpenedFrame || Time.unscaledTime < m_NextShot)
                return;
            m_NextShot = Time.unscaledTime + k_ShutterSeconds;
            var camera = Camera.main;
            var subject = InFrame(m_Director);
            if (subject == null || camera == null)
            {
                Audio.GameAudio.PlayLocal(Audio.SoundId.Shutter);
                Toast("Camera", "Lovely. Very artistic. But there's nobody from the crew in it.", false);
                return;
            }
            // The picture covers exactly what the frame shows.
            var fieldOfView = 2f * Mathf.Atan(Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * k_FrameShare) * Mathf.Rad2Deg;
            m_LastPicture = World.PhotoCamera.Take(camera.transform.position, camera.transform.rotation, fieldOfView);
            m_LastSubject = subject.DisplayName;
            m_Director.RequestPhoto(subject.OwnerClientId, m_LastPicture);
        }

        void OnPhotoAnswered(PhotoResult result, IllegalAct act)
        {
            switch (result)
            {
                case PhotoResult.Kept:
                    Toast("Got them!", $"{m_LastSubject}, {PhotoRules.Describe(act)}. The photo is good for a day. Post it in a snitch box, or don't. You monster.", false);
                    ShowPhoto($"{m_LastSubject}, {PhotoRules.Describe(act)}", m_LastPicture);
                    break;
                case PhotoResult.Innocent:
                    Toast("Camera", $"A nice picture of {m_LastSubject}, doing nothing wrong. No use to the Ministry.", false);
                    break;
                case PhotoResult.OutOfSight:
                    Toast("Camera", "Blurry. Get closer, with a clear view.", true);
                    break;
                case PhotoResult.SwitchedOff:
                    Toast("Camera", "The host has switched snitching on friends off, so this one is just for the album.", false);
                    break;
                default:
                    Toast("Camera", "Not now.", true);
                    break;
            }
            m_LastPicture = null;
        }

        void UpdatePrint()
        {
            if (Time.unscaledTime < m_PrintUntil)
                return;
            if (m_PrintTexture) Destroy(m_PrintTexture);
            m_PrintTexture = null;
            if (s_Prints.Count == 0)
            {
                SetVisible(m_Print, false);
                return;
            }
            var print = s_Prints.Dequeue();
            m_PrintTexture = LoadPicture(print.Picture);
            if (m_PrintTexture == null)
                return;
            m_PrintImage.image = m_PrintTexture;
            m_PrintCaption.text = print.Caption;
            m_PrintUntil = Time.unscaledTime + k_PrintSeconds;
            SetVisible(m_Print, true);
        }

        /// <summary>A photo as a texture (the caller destroys it), or null when it can't be read.</summary>
        internal static Texture2D LoadPicture(byte[] picture)
        {
            if (picture == null || picture.Length == 0)
                return null;
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (texture.LoadImage(picture, true) && texture.width <= 1024 && texture.height <= 1024)
                return texture;
            Destroy(texture);
            return null;
        }
    }
}
