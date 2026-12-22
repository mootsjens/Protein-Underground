using ProteinUnderground.World;
using UnityEditor;
using UnityEngine;

namespace ProteinUnderground.Editor
{
    [CustomEditor(typeof(ModularNpc)), CanEditMultipleObjects]
    public sealed class ModularNpcEditor : UnityEditor.Editor
    {
        [MenuItem("Protein Underground/Characters/Add Modular NPC")]
        [MenuItem("GameObject/Protein Underground/Modular NPC",false,10)]
        static void Add(MenuCommand command)
        {
            var root = new GameObject("Modular NPC");
            if (command?.context is GameObject parent) GameObjectUtility.SetParentAndAlign(root,parent);
            else if (SceneView.lastActiveSceneView)
            {
                var point = SceneView.lastActiveSceneView.pivot;
                root.transform.position = new Vector3(point.x,0,point.z);
            }
            var npc = root.AddComponent<ModularNpc>();
            npc.characterMaterial = NpcRosterBuilder.Material;
            npc.Refresh();
            Undo.RegisterCreatedObjectUndo(root,"Add Modular NPC");
            Selection.activeGameObject = root;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var muscle = serializedObject.FindProperty("muscle");
            EditorGUILayout.PropertyField(muscle);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Skinny")) muscle.floatValue=0;
                if (GUILayout.Button("Athletic")) muscle.floatValue=45;
                if (GUILayout.Button("Bodybuilder")) muscle.floatValue=100;
            }
            EditorGUILayout.PropertyField(serializedObject.FindProperty("height"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("seated"));
            var style = serializedObject.FindProperty("appearance");
            void Group(string title,params string[] fields)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(title,EditorStyles.boldLabel);
                foreach (string field in fields) EditorGUILayout.PropertyField(style.FindPropertyRelative(field));
            }
            Group("Head","skin","eyes","hair","facialHair","hairColour");
            Group("Wardrobe","clothes","shirt","trousers","hat","glasses","badge");
            Group("Finery","neck","shoes","gloves","cane","accent");
            serializedObject.ApplyModifiedProperties();
            if (!GUILayout.Button("Shuffle face and clothes")) return;
            Undo.RecordObjects(targets,"Shuffle NPC appearance");
            var rng = new System.Random();
            foreach (ModularNpc npc in targets)
            {
                ref var a = ref npc.appearance;
                a.skin=(NpcAppearance.Skin)rng.Next(4);
                a.eyes=(NpcAppearance.Eyes)rng.Next(4);
                a.hair=(NpcAppearance.Hair)rng.Next(4);
                a.facialHair=(NpcAppearance.Beard)rng.Next(4);
                a.clothes=(NpcAppearance.Outfit)rng.Next(4);
                a.shirt=Color.HSVToRGB((float)rng.NextDouble(),.64f,.84f);
                a.trousers=Color.HSVToRGB((float)rng.NextDouble(),.33f,.32f);
                npc.Refresh();
                PrefabUtility.RecordPrefabInstancePropertyModifications(npc);
                EditorUtility.SetDirty(npc);
            }
        }
    }
}
