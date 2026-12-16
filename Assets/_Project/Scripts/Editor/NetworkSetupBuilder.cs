using System.Collections.Generic;
using ProteinUnderground.Economy;
using ProteinUnderground.Interaction;
using ProteinUnderground.Networking;
using ProteinUnderground.Player;
using ProteinUnderground.UI;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProteinUnderground.Editor
{
    /// <summary>
    /// Creates the networked player prefab and the scene objects that host and join games:
    /// NetworkManager + UnityTransport, SessionService and the UI Toolkit menu.
    /// Safe to run again: it updates what is already there.
    /// </summary>
    public static class NetworkSetupBuilder
    {
        const string k_PlayerPrefabPath = "Assets/_Project/Prefabs/Player.prefab";
        const string k_DustMaterialPath = "Assets/_Project/Art/Greybox/Player_Dust.mat";
        const string k_PlayerMaterialPath = "Assets/_Project/Art/Greybox/GB_Player.mat";
        const string k_PanelSettingsPath = "Assets/_Project/UI/GamePanelSettings.asset";
        const string k_MenuUxmlPath = "Assets/_Project/UI/GameMenu.uxml";
        const string k_NetworkPrefabsPath = "Assets/DefaultNetworkPrefabs.asset";

        [MenuItem("Protein Underground/Set Up Networking and UI", priority = 1)]
        public static void SetupMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            Debug.Log(Setup());
        }

        public static string Setup()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GreyboxBuilder.ScenePath)
                scene = EditorSceneManager.OpenScene(GreyboxBuilder.ScenePath, OpenSceneMode.Single);

            var prefab = BuildPlayerPrefab();
            var networkManager = SetupNetworkManager(prefab);
            SetupSessionService();
            SetupMenuUI();

            // Every co-op instance must keep simulating while its window is unfocused.
            PlayerSettings.runInBackground = true;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Networking set up: player prefab '{prefab.name}', NetworkManager '{networkManager.name}'.";
        }

        // ------------------------------------------------------------------ player prefab

        static GameObject BuildPlayerPrefab()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(k_PlayerMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", Color.white);
                material.SetFloat("_Smoothness", 0.2f);
                AssetDatabase.CreateAsset(material, k_PlayerMaterialPath);
            }

            var root = new GameObject("Player");
            try
            {
                root.AddComponent<NetworkObject>();

                var controller = root.AddComponent<CharacterController>();
                controller.height = 1.8f;
                controller.radius = 0.35f;
                controller.center = new Vector3(0f, 0.9f, 0f);
                controller.stepOffset = 0.4f;
                controller.skinWidth = 0.04f;

                var networkTransform = root.AddComponent<NetworkTransform>();
                networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
                networkTransform.SyncRotAngleX = false;
                networkTransform.SyncRotAngleZ = false;
                networkTransform.SyncScaleX = false;
                networkTransform.SyncScaleY = false;
                networkTransform.SyncScaleZ = false;
                networkTransform.Interpolate = true;

                // Body: a 2 m capsule scaled to the player's height, tinted with the player colour.
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                Object.DestroyImmediate(body.GetComponent<Collider>());
                body.transform.SetParent(root.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
                body.GetComponent<MeshRenderer>().sharedMaterial = material;

                // Visor: shows which way the player is facing.
                var visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visor.name = "Visor";
                Object.DestroyImmediate(visor.GetComponent<Collider>());
                visor.transform.SetParent(body.transform, false);
                visor.transform.localPosition = new Vector3(0f, 0.6f, 0.4f);
                visor.transform.localScale = new Vector3(0.75f, 0.18f, 0.35f);
                visor.GetComponent<MeshRenderer>().sharedMaterial =
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Greybox/GB_Accent.mat") ?? material;

                // First-person camera, enabled only for the owner at runtime.
                var cameraRoot = new GameObject("CameraRoot").transform;
                cameraRoot.SetParent(root.transform, false);
                cameraRoot.localPosition = new Vector3(0f, 1.65f, 0f);
                var cameraGo = new GameObject("PlayerCamera");
                cameraGo.transform.SetParent(cameraRoot, false);
                var camera = cameraGo.AddComponent<Camera>();
                camera.nearClipPlane = 0.05f;
                camera.farClipPlane = 600f;
                camera.fieldOfView = 70f;
                camera.enabled = false;
                var listener = cameraGo.AddComponent<AudioListener>();
                listener.enabled = false;

                // Floating name tag for everyone else.
                var tagGo = new GameObject("NameTag");
                tagGo.transform.SetParent(root.transform, false);
                tagGo.transform.localPosition = new Vector3(0f, 2.25f, 0f);
                var text = tagGo.AddComponent<TextMesh>();
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                text.font = font;
                text.fontSize = 48;
                text.characterSize = 0.03f;
                text.anchor = TextAnchor.MiddleCenter;
                text.alignment = TextAlignment.Center;
                text.fontStyle = FontStyle.Bold;
                text.text = "Player";
                tagGo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                tagGo.AddComponent<NameTag>();

                var identity = root.AddComponent<PlayerIdentity>();
                var fps = root.AddComponent<FirstPersonController>();

                var identitySo = new SerializedObject(identity);
                var tinted = identitySo.FindProperty("m_TintedRenderers");
                tinted.arraySize = 1;
                tinted.GetArrayElementAtIndex(0).objectReferenceValue = body.GetComponent<MeshRenderer>();
                identitySo.FindProperty("m_NameTag").objectReferenceValue = text;
                identitySo.ApplyModifiedPropertiesWithoutUndo();

                var fpsSo = new SerializedObject(fps);
                fpsSo.FindProperty("m_CameraRoot").objectReferenceValue = cameraRoot;
                fpsSo.FindProperty("m_Camera").objectReferenceValue = camera;
                fpsSo.FindProperty("m_AudioListener").objectReferenceValue = listener;
                fpsSo.FindProperty("m_Body").objectReferenceValue = body.transform;
                fpsSo.ApplyModifiedPropertiesWithoutUndo();

                // Milestone 3: a host-owned backpack and the look-and-press-E interactor.
                var backpack = root.AddComponent<InventoryContainer>();
                var backpackSo = new SerializedObject(backpack);
                backpackSo.FindProperty("m_Kind").enumValueIndex = (int)ContainerKind.Backpack;
                backpackSo.FindProperty("m_DisplayName").stringValue = "Backpack";
                // Milestone 7: two extra slots that only open up while the player is Toned; 0.1.8: two more for the bigger backpack upgrade.
                backpackSo.FindProperty("m_LockedExtraSlots").intValue = 4;
                backpackSo.ApplyModifiedPropertiesWithoutUndo();

                var interactor = root.AddComponent<PlayerInteractor>();
                var interactorSo = new SerializedObject(interactor);
                interactorSo.FindProperty("m_Camera").objectReferenceValue = camera;
                interactorSo.ApplyModifiedPropertiesWithoutUndo();

                // Milestone 5: personal heat, searches and jail state (written by the host).
                root.AddComponent<Law.PlayerHeat>();

                // Milestone 7: muscle (Noodle or Toned), written by the host.
                root.AddComponent<Gains.PlayerMuscle>();

                // 0.1.8: a white coat of spilled whey (shown while the host says the player is dusty).
                var dustMaterial = AssetDatabase.LoadAssetAtPath<Material>(k_DustMaterialPath);
                if (dustMaterial == null)
                {
                    dustMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    dustMaterial.SetColor("_BaseColor", new Color(0.97f, 0.96f, 0.9f));
                    dustMaterial.SetFloat("_Smoothness", 0f);
                    AssetDatabase.CreateAsset(dustMaterial, k_DustMaterialPath);
                }
                var dust = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                dust.name = "DustCoat";
                Object.DestroyImmediate(dust.GetComponent<Collider>());
                dust.transform.SetParent(body.transform, false);
                dust.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                dust.transform.localScale = new Vector3(1.06f, 0.8f, 1.06f);
                dust.GetComponent<MeshRenderer>().sharedMaterial = dustMaterial;
                dust.SetActive(false);
                var playerDust = root.AddComponent<Progress.PlayerDust>();
                var dustSo = new SerializedObject(playerDust);
                dustSo.FindProperty("m_Coat").objectReferenceValue = dust;
                dustSo.ApplyModifiedPropertiesWithoutUndo();

                // Saving over the same path keeps the prefab's GUID, so references survive rebuilds.
                return PrefabUtility.SaveAsPrefabAsset(root, k_PlayerPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        // ------------------------------------------------------------------ scene objects

        static NetworkManager SetupNetworkManager(GameObject playerPrefab)
        {
            var networkManager = Object.FindAnyObjectByType<NetworkManager>();
            if (networkManager == null)
                networkManager = new GameObject("NetworkManager").AddComponent<NetworkManager>();

            var transport = networkManager.GetComponent<UnityTransport>();
            if (transport == null)
                transport = networkManager.gameObject.AddComponent<UnityTransport>();

            networkManager.NetworkConfig ??= new NetworkConfig();
            networkManager.NetworkConfig.NetworkTransport = transport;
            networkManager.NetworkConfig.PlayerPrefab = playerPrefab;
            networkManager.NetworkConfig.ConnectionApproval = false;
            networkManager.NetworkConfig.EnableSceneManagement = true;

            var prefabsList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(k_NetworkPrefabsPath);
            if (prefabsList != null)
            {
                var lists = networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists ??= new List<NetworkPrefabsList>();
                if (!lists.Contains(prefabsList))
                    lists.Add(prefabsList);
            }

            EditorUtility.SetDirty(networkManager);
            EditorUtility.SetDirty(transport);
            return networkManager;
        }

        static void SetupSessionService()
        {
            if (Object.FindAnyObjectByType<SessionService>() == null)
                new GameObject("SessionService").AddComponent<SessionService>();
        }

        static void SetupMenuUI()
        {
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(k_PanelSettingsPath);
            if (panelSettings == null)
            {
                panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panelSettings.referenceResolution = new Vector2Int(1920, 1080);
                panelSettings.match = 0.5f;
                AssetDatabase.CreateAsset(panelSettings, k_PanelSettingsPath);
            }

            var controller = Object.FindAnyObjectByType<GameMenuController>();
            GameObject go;
            if (controller != null)
            {
                go = controller.gameObject;
            }
            else
            {
                go = new GameObject("GameMenu");
                go.AddComponent<UIDocument>();
                go.AddComponent<GameMenuController>();
            }

            var document = go.GetComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(k_MenuUxmlPath);
            EditorUtility.SetDirty(document);
        }
    }
}
