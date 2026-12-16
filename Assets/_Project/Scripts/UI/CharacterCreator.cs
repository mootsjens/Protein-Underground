using System;
using ProteinUnderground.Player;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ProteinUnderground.UI
{
    public sealed class CharacterCreator : IDisposable
    {
        readonly VisualElement m_Options;
        readonly Image m_Preview;
        readonly Button m_Zoom;
        readonly Action<ushort> m_Confirm;
        readonly GameObject m_Stage;
        readonly Camera m_Camera;
        readonly RenderTexture m_Texture;
        readonly Material m_Material;
        CharacterModel m_Model;
        CharacterLook m_Look;
        bool m_CloseUp;
#if UNITY_EDITOR
        readonly VisualElement m_TestPanel = new VisualElement();
        readonly SliderInt m_TestStrength = new SliderInt(0, 150);
        FlexPose m_TestPose;
#endif
        int m_DragPointer = -1;
        float m_LastX;

        public CharacterCreator(VisualElement panel, Action<ushort> confirm, Action cancel)
        {
            m_Confirm = confirm;
            m_Look = new CharacterLook(PlayerProfile.Look);
            m_Options = panel.Q("creatorOptions");
            m_Preview = panel.Q<Image>("characterPreview");
            m_Stage = new GameObject("Dressing room");
            m_Stage.transform.position = new Vector3(0, -100, 0);
            m_Texture = new RenderTexture(640, 896, 24) { name = "Character preview" };
            m_Preview.image = m_Texture;
            m_Preview.scaleMode = ScaleMode.ScaleToFit;
            m_Preview.pickingMode = PickingMode.Position;
            m_Preview.RegisterCallback<PointerDownEvent>(BeginDrag);
            m_Preview.RegisterCallback<PointerMoveEvent>(RotatePreview);
            m_Preview.RegisterCallback<PointerUpEvent>(EndDrag);
            m_Preview.RegisterCallback<PointerCancelEvent>(CancelDrag);
            m_Preview.RegisterCallback<PointerCaptureOutEvent>(LostCapture);
            m_Camera = new GameObject("Portrait camera").AddComponent<Camera>();
            m_Camera.transform.SetParent(m_Stage.transform, false);
            m_Camera.transform.localRotation = Quaternion.Euler(0, 180, 0);
            m_Camera.orthographic = true;
            m_Camera.nearClipPlane = .1f;
            m_Camera.farClipPlane = 5;
            m_Camera.clearFlags = CameraClearFlags.SolidColor;
            m_Camera.backgroundColor = new Color(.76f, .76f, .77f);
            m_Camera.targetTexture = m_Texture;
            var light = new GameObject("Portrait light").AddComponent<Light>();
            light.transform.SetParent(m_Stage.transform, false);
            light.transform.localPosition = new Vector3(.65f, 1.95f, 1.15f);
            light.type = LightType.Point;
            light.range = 4;
            light.intensity = 1.6f;
            var fill = new GameObject("Portrait fill").AddComponent<Light>();
            fill.transform.SetParent(m_Stage.transform, false);
            fill.transform.localPosition = new Vector3(-1.2f, 1.3f, 1.3f);
            fill.type = LightType.Point;
            fill.range = 4;
            fill.intensity = 1.35f;

            var prefab = NetworkManager.Singleton.NetworkConfig.PlayerPrefab;
            m_Material = prefab.transform.Find("Body").GetComponent<Renderer>().sharedMaterial;
            AddChoice(Feature.Hair, "Hair", "Side sweep", "Curls", "Top knot", "Bald");
            AddChoice(Feature.FacialHair, "Facial hair", "Clean shave", "Moustache", "Goatee", "Full beard");
            AddChoice(Feature.Eyes, "Eyes", "Bright", "Suspicious", "Wide blue", "Raised brow");
            AddChoice(Feature.SkinTone, "Skin tone", "Peach", "Tan", "Chestnut", "Espresso");
            AddChoice(Feature.Clothes, "Clothes", "Charcoal tee", "Teal tank", "Plum hoodie", "Navy stripes");
            var actions = new VisualElement();
            actions.AddToClassList("button-row");
            m_Options.Add(actions);
            m_Zoom = AddButton(actions, "FACE", ToggleZoom);
            AddButton(actions, "BACK", cancel);
            // The Kevin Job (0.1.31): day one is Big Ron's story mission, unless you already know the business.
            Button story = null;
            story = AddButton(m_Options, StoryLabel(), () =>
            {
                Progress.StoryMission.Skipped = !Progress.StoryMission.Skipped;
                story.text = StoryLabel();
            });
            story.AddToClassList("game-button--secondary");
            var start = AddButton(m_Options, "START GAME", () => m_Confirm(m_Look.Code));
            start.AddToClassList("game-button--host");
#if UNITY_EDITOR
            // This affects only the portrait. Confirm still passes just the cosmetic look.
            var caption = new Label("Strength preview · 0%");
            caption.AddToClassList("creator-hint");
            m_TestPanel.Add(caption);
            m_TestStrength.style.height = 28;
            m_TestPanel.Add(m_TestStrength);
            AddButton(m_TestPanel, "CYCLE FLEX POSE", () =>
            {
                m_TestPose = m_TestPose.Next();
                m_Model.Pose = m_TestPose;
                if (m_CloseUp)
                    ToggleZoom();
            });
            m_Preview.parent.Add(m_TestPanel);
            m_TestStrength.RegisterValueChangedCallback(evt =>
            {
                caption.text = evt.newValue > 100
                    ? $"Strength preview · {evt.newValue}% (juiced)"
                    : $"Strength preview · {evt.newValue}%";
                PreviewStrength();
            });
#endif
            FramePreview();
            Rebuild();
        }

        static string StoryLabel() => Progress.StoryMission.Skipped ? "DAY ONE: I KNOW THE DRILL" : "DAY ONE: BIG RON'S JOB";

        static Button AddButton(VisualElement parent, string text, Action action)
        {
            var button = new Button(action) { text = text };
            button.AddToClassList("game-button");
            button.AddToClassList("creator-button");
            parent.Add(button);
            return button;
        }

        void AddChoice(Feature feature, string title, params string[] names)
        {
            var heading = new Label(title);
            heading.AddToClassList("field-label");
            m_Options.Add(heading);
            var row = new VisualElement();
            row.AddToClassList("creator-row");
            var value = new Label(names[m_Look[feature]]);
            value.AddToClassList("creator-value");
            void Change(int direction)
            {
                m_Look = m_Look.Cycle(feature, direction);
                value.text = names[m_Look[feature]];
                Rebuild();
            }
            AddButton(row, "<", () => Change(-1));
            row.Add(value);
            AddButton(row, ">", () => Change(1));
            m_Options.Add(row);
        }

        void BeginDrag(PointerDownEvent evt)
        {
            if (evt.button != 0 || m_DragPointer >= 0)
                return;
            m_LastX = evt.position.x;
            m_DragPointer = evt.pointerId;
            m_Preview.CapturePointer(m_DragPointer);
        }

        void RotatePreview(PointerMoveEvent evt)
        {
            if (evt.pointerId != m_DragPointer)
                return;
            var delta = evt.position.x - m_LastX;
            m_LastX = evt.position.x;
            // The portrait camera faces -Z, so positive yaw turns towards screen left.
            m_Model.transform.Rotate(0, -delta * 240f / Mathf.Max(1, m_Preview.worldBound.width), 0);
        }

        void EndDrag(PointerUpEvent evt) => ReleaseDrag(evt.pointerId);
        void CancelDrag(PointerCancelEvent evt) => ReleaseDrag(evt.pointerId);

        void LostCapture(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == m_DragPointer)
                m_DragPointer = -1;
        }

        void ReleaseDrag(int pointer)
        {
            if (pointer < 0 || pointer != m_DragPointer)
                return;
            m_DragPointer = -1;
            m_Preview.ReleasePointer(pointer);
        }

        void ToggleZoom()
        {
            m_CloseUp = !m_CloseUp;
            FramePreview();
        }

        void FramePreview()
        {
            m_Zoom.text = m_CloseUp ? "FULL BODY" : "FACE";
            m_Camera.orthographicSize = m_CloseUp ? .258f : .96f;
            m_Camera.transform.localPosition = new Vector3(0, m_CloseUp ? 1.58f : .91f, 3);
        }

#if UNITY_EDITOR
        void PreviewStrength()
        {
            m_Model.SetPhysique(m_TestStrength.value / 100f);
            m_Model.SetOvergrowth(Mathf.InverseLerp(100, m_TestStrength.highValue, m_TestStrength.value));
        }
#endif

        void Rebuild()
        {
            var rotation = Quaternion.identity;
            if (m_Model != null)
            {
                rotation = m_Model.transform.localRotation;
                m_Model.gameObject.SetActive(false);
                Object.Destroy(m_Model.gameObject);
            }
            m_Model = CharacterModel.Create(m_Stage.transform, m_Material, m_Look);
            m_Model.transform.localRotation = rotation;
#if UNITY_EDITOR
            PreviewStrength();
            m_Model.Pose = m_TestPose;
#endif
        }

        public void Dispose()
        {
#if UNITY_EDITOR
            m_TestPanel.RemoveFromHierarchy();
#endif
            ReleaseDrag(m_DragPointer);
            m_Preview.UnregisterCallback<PointerDownEvent>(BeginDrag);
            m_Preview.UnregisterCallback<PointerMoveEvent>(RotatePreview);
            m_Preview.UnregisterCallback<PointerUpEvent>(EndDrag);
            m_Preview.UnregisterCallback<PointerCancelEvent>(CancelDrag);
            m_Preview.UnregisterCallback<PointerCaptureOutEvent>(LostCapture);
            m_Options.Clear();
            m_Preview.image = null;
            // On scene unload Unity can destroy the stage before the menu's OnDisable.
            if (m_Camera != null)
                m_Camera.targetTexture = null;
            if (m_Stage != null)
            {
                m_Stage.SetActive(false);
                Object.Destroy(m_Stage);
            }
            if (m_Texture != null)
            {
                m_Texture.Release();
                Object.Destroy(m_Texture);
            }
        }
    }
}
