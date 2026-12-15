using System;
using UnityEditor;
using UnityEngine;
using House = ProteinUnderground.World.ModularHouse;

namespace ProteinUnderground.Editor
{
    [CustomEditor(typeof(House)), CanEditMultipleObjects]
    public sealed class ModularHouseEditor : UnityEditor.Editor
    {
        static readonly System.Random Random = new();

        [MenuItem("GameObject/Protein Underground/Modular House", false, 10)]
        [MenuItem("Protein Underground/Houses/Add Modular House")]
        static void Create(MenuCommand command)
        {
            var go = ObjectFactory.CreateGameObject("Modular House", typeof(House));
            var parent = command.context as GameObject;
            if (parent) GameObjectUtility.SetParentAndAlign(go, parent);
            else if (SceneView.lastActiveSceneView)
            {
                var p = SceneView.lastActiveSceneView.pivot;
                go.transform.position = new(Mathf.Round(p.x), 0, Mathf.Round(p.z));
            }
            Undo.RegisterCreatedObjectUndo(go,"Add modular house");
            Selection.activeGameObject = go;
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Front faces local +Z. Allow 13 × 14 m for the lot, plus 5 m on the garage side. Exterior only.", MessageType.Info);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Cottage")) Change(Cottage);
            if (GUILayout.Button("Shuffle design")) Change(Shuffle);
            EditorGUILayout.EndHorizontal();
            serializedObject.Update();
            var paint = serializedObject.FindProperty("paint");
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            foreach (House.Paint tone in Enum.GetValues(typeof(House.Paint)))
            {
                var rect = GUILayoutUtility.GetRect(16, 24, GUILayout.ExpandWidth(true));
                bool active = !paint.hasMultipleDifferentValues && paint.enumValueIndex == (int)tone;
                if (GUI.Button(rect,new GUIContent("",ObjectNames.NicifyVariableName(tone.ToString())),GUIStyle.none))
                    paint.enumValueIndex = (int)tone;
                rect.width -= 2;
                if (active) EditorGUI.DrawRect(rect,Color.white);
                EditorGUI.DrawRect(new RectOffset(2,2,2,2).Remove(rect),House.Swatch(tone));
            }
            EditorGUILayout.EndHorizontal();
            DrawPropertiesExcluding(serializedObject, "m_Script");
            serializedObject.ApplyModifiedProperties();
        }

        static T Pick<T>() where T : Enum
        {
            var values = Enum.GetValues(typeof(T));
            return (T)values.GetValue(Random.Next(values.Length));
        }

        static void Cottage(House h)
        {
            h.twoStoreys = true;
            h.walls = House.Wall.Clapboard;
            h.paint = House.Paint.Honey;
            h.roof = House.Roof.ClayGable;
            h.windows = House.Window.Shutters;
            h.door = House.Door.Cottage;
            h.porch = House.Porch.Canopy;
            h.garage = House.Garage.None;
            h.gutters = House.Gutter.Copper;
            h.chimney = House.Chimney.Brick;
            h.fence = House.Fence.Picket;
            h.decorations = House.Detail.Lanterns | House.Detail.Flowers | House.Detail.Mailbox | House.Detail.Shrubs;
        }

        static void Shuffle(House h)
        {
            h.twoStoreys = Random.Next(2) == 0;
            h.walls = Pick<House.Wall>();
            h.paint = Pick<House.Paint>();
            h.roof = Pick<House.Roof>();
            h.windows = Pick<House.Window>();
            h.door = Pick<House.Door>();
            h.porch = Pick<House.Porch>();
            h.garage = Pick<House.Garage>();
            h.garageOnLeft = Random.Next(2) == 0;
            h.gutters = Pick<House.Gutter>();
            h.chimney = Pick<House.Chimney>();
            h.fence = Pick<House.Fence>();
            h.decorations = (House.Detail)Random.Next(32);
        }

        void Change(Action<House> action)
        {
            Undo.RecordObjects(targets, "Change house design");
            foreach (House h in targets)
            {
                action(h);
                PrefabUtility.RecordPrefabInstancePropertyModifications(h);
                EditorUtility.SetDirty(h);
                h.Rebuild();
            }
        }
    }
}
