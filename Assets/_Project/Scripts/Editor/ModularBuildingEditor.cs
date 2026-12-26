using UnityEditor;
using UnityEngine;
using Building = ProteinUnderground.World.ModularBuilding;
using Paint = ProteinUnderground.World.ModularHouse.Paint;
using static ProteinUnderground.World.ModularBuilding;

namespace ProteinUnderground.Editor
{
    [CustomEditor(typeof(Building)), CanEditMultipleObjects]
    public class ModularBuildingEditor : UnityEditor.Editor
    {
        [MenuItem("GameObject/Protein Underground/Modular Building",false,10)]
        [MenuItem("Protein Underground/Houses/Add Modular Building")]
        static void Add(MenuCommand command)
        {
            var go = ObjectFactory.CreateGameObject("Modular Building",typeof(Building));
            if (command?.context is GameObject parent) GameObjectUtility.SetParentAndAlign(go,parent);
            else if (SceneView.lastActiveSceneView)
            {
                var p = SceneView.lastActiveSceneView.pivot;
                go.transform.position = new(Mathf.Round(p.x),0,Mathf.Round(p.z));
            }
            Undo.RegisterCreatedObjectUndo(go,"Add modular building");
            Selection.activeGameObject = go;
        }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox("Front faces local +Z. Choose street faces for entrances and displays. Remaining walls face service lanes.",MessageType.Info);
            if (GUILayout.Button("Shuffle architecture"))
            {
                Undo.RecordObjects(targets,"Shuffle architecture");
                var random = new System.Random();
                foreach (Building b in targets)
                {
                    b.paint = (Paint)random.Next(10);
                    b.secondary = (Paint)(((int)b.paint+random.Next(1,10))%10);
                    b.trim = (Trim)random.Next(5);
                    b.windows = (Glazing)random.Next(4);
                    b.finish = (Finish)random.Next(4);
                    b.roof = (Skyline)random.Next(4);
                    b.rooftop = (Rooftop)random.Next(4);
                    b.variation = random.Next(100);
                    b.Rebuild();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(b);
                    EditorUtility.SetDirty(b);
                }
            }
            DrawDefaultInspector();
        }

        internal static Building CreateLot(Transform parent,int index,Vector3 centre,Vector3 size)
        {
            var root = new GameObject($"Building_{index:00}");
            root.transform.SetParent(parent,false);
            root.transform.localPosition = new(centre.x,0,centre.z);
            var b = root.AddComponent<Building>();
            b.width=size.x;
            b.depth=size.z;
            b.height=size.y;
            b.variation=index*5;
            b.premises = index switch { 1 => Building.Site.Workshop, 2 => Building.Site.Laundrette, 4 => Building.Site.Hall, 5 => Building.Site.Diner, 7 => Building.Site.RationDepot, 6 => Building.Site.Depot, _ => Building.Site.None };
            void Design(Street streets, Frontage use, Paint paint, Paint second, Trim trim, Finish finish,
                Skyline roof, Glazing windows, Rooftop top)
            {
                b.streets=streets; b.frontage=use; b.paint=paint; b.secondary=second; b.trim=trim;
                b.finish=finish; b.roof=roof; b.windows=windows; b.rooftop=top;
            }
            const Street both = Street.Front | Street.Back;
            switch(index)
            {
                case 0: Design(Street.Front,Frontage.Workshops,Paint.Coral,Paint.Apricot,Trim.Navy,Finish.Masonry,Skyline.Stepped,Glazing.Factory,Rooftop.Vents); break;
                case 1: Design(Street.Front|Street.Right,Frontage.Mixed,Paint.Honey,Paint.Teal,Trim.Pine,Finish.Plaster,Skyline.Mansard,Glazing.Arched,Rooftop.Chimneys); break;
                case 2: Design(Street.Front|Street.Left,Frontage.Shops,Paint.Sage,Paint.Milk,Trim.Cranberry,Finish.PaintedBoards,Skyline.Gables,Glazing.Shutters,Rooftop.Chimneys); break;
                case 3: Design(Street.Front,Frontage.Apartments,Paint.Denim,Paint.Sky,Trim.Navy,Finish.Masonry,Skyline.Cornice,Glazing.Sash,Rooftop.WaterTower); break;
                case 4: Design(both,Frontage.Mixed,Paint.Teal,Paint.Lavender,Trim.Plum,Finish.Timber,Skyline.Gables,Glazing.Sash,Rooftop.Chimneys); break;
                case 5:
                    Design(both|Street.Right,Frontage.Shops,Paint.Coral,Paint.Honey,Trim.Navy,Finish.Masonry,Skyline.Stepped,Glazing.Arched,Rooftop.Chimneys);
                    b.billboardSide=Street.Right; b.billboardOffset=12;
                    break;
                case 6: Design(both|Street.Left,Frontage.Apartments,Paint.Sky,Paint.Sage,Trim.Pine,Finish.Plaster,Skyline.Mansard,Glazing.Shutters,Rooftop.Vents); break;
                case 7:
                    Design(Street.Back|Street.Right,Frontage.Mixed,Paint.Lavender,Paint.Milk,Trim.Plum,Finish.PaintedBoards,Skyline.Gables,Glazing.Shutters,Rooftop.Chimneys);
                    b.billboardSide=Street.Right; b.billboardOffset=-.5f;
                    break;
                case 8:
                    Design(Street.Back|Street.Left,Frontage.Shops,Paint.Honey,Paint.Sage,Trim.Pine,Finish.Masonry,Skyline.Stepped,Glazing.Arched,Rooftop.WaterTower);
                    BurrowsExpansionBuilder.MakeRoom(b);
                    break;
                case 9: Design(Street.Back,Frontage.Workshops,Paint.Cranberry,Paint.Apricot,Trim.Navy,Finish.Timber,Skyline.Cornice,Glazing.Factory,Rooftop.Vents); break;
                default: throw new System.ArgumentOutOfRangeException(nameof(index));
            }
            b.Rebuild();
            return b;
        }
    }
}
