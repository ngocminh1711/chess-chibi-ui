using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ChibiRealms.Editor
{
    public static class ChibiModelBaker
    {
        private const string Source = "Assets/_Project/ArtSource";
        private const string Models = "Assets/_Project/Resources/Models";
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly Dictionary<PrimitiveType, Mesh> Primitives = new Dictionary<PrimitiveType, Mesh>();
        private static readonly Dictionary<string, List<CombineInstance>> Parts = new Dictionary<string, List<CombineInstance>>();

        [MenuItem("Chibi Realms/Bake chibi models")]
        public static void Bake()
        {
            Directory.CreateDirectory(Source + "/Materials");
            Directory.CreateDirectory(Source + "/Meshes");
            Directory.CreateDirectory(Models);
            AssetDatabase.Refresh();
            AddMaterial("skin", new Color(1f, .74f, .53f));
            AddMaterial("hair", new Color(.19f, .10f, .09f));
            AddMaterial("eyes", new Color(.045f, .055f, .085f));
            AddMaterial("shine", new Color(1f, .94f, .79f));
            AddMaterial("gold", new Color(.96f, .66f, .20f));
            AddMaterial("ivory", new Color(.95f, .86f, .66f));
            AddMaterial("navy", new Color(.13f, .19f, .36f));
            AddMaterial("red", new Color(.70f, .13f, .13f));
            AddMaterial("jade", new Color(.10f, .43f, .39f));
            AddMaterial("silver", new Color(.65f, .75f, .81f));
            AddMaterial("brown", new Color(.35f, .19f, .10f));
            AddMaterial("blush", new Color(.93f, .40f, .34f));
            foreach (var type in new[] { PrimitiveType.Sphere, PrimitiveType.Cube, PrimitiveType.Cylinder, PrimitiveType.Capsule })
            {
                var temporary = GameObject.CreatePrimitive(type);
                Primitives[type] = temporary.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(temporary);
            }
            string[] chess = { "king", "queen", "rook", "bishop", "knight", "pawn" };
            string[] xiangqi = { "general", "chariot", "horse", "elephant", "advisor", "cannon", "soldier" };
            foreach (string side in new[] { "white", "black" })
                foreach (string role in chess) Make("chess-" + side + "-" + role, role, side == "white" ? "ivory" : "navy", false);
            foreach (string side in new[] { "red", "black" })
                foreach (string role in xiangqi) Make("xiangqi-" + side + "-" + role, role, side == "red" ? "red" : "jade", true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void AddMaterial(string name, Color color)
        {
            string path = Source + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard")) { name = name, color = color };
                AssetDatabase.CreateAsset(material, path);
            }
            Materials[name] = material;
        }

        private static void Part(string material, PrimitiveType type, Vector3 position, Vector3 scale, Vector3 rotation)
        {
            if (!Parts.TryGetValue(material, out var list)) Parts[material] = list = new List<CombineInstance>();
            list.Add(new CombineInstance {
                mesh = Primitives[type],
                transform = Matrix4x4.TRS(position, Quaternion.Euler(rotation), scale)
            });
        }

        private static void Ball(string m, float x, float y, float z, float a, float b, float c)
            => Part(m, PrimitiveType.Sphere, new Vector3(x,y,z), new Vector3(a,b,c), Vector3.zero);
        private static void Box(string m, float x, float y, float z, float a, float b, float c, float angle = 0)
            => Part(m, PrimitiveType.Cube, new Vector3(x,y,z), new Vector3(a,b,c), new Vector3(0,0,angle));
        private static void Disc(string m, float y, float diameter, float halfHeight)
            => Part(m, PrimitiveType.Cylinder, new Vector3(0,y,0), new Vector3(diameter,halfHeight,diameter), Vector3.zero);

        private static void Make(string name, string role, string cloth, bool east)
        {
            Parts.Clear();
            Disc("brown", .07f, .88f, .06f);
            Disc("gold", .14f, .85f, .025f);
            Disc(cloth, .18f, .76f, .035f);
            Ball(cloth, 0,.44f,.17f, .52f,.49f,.17f);
            Ball(cloth, 0,.39f,0, .49f,.49f,.39f);
            Disc("gold", .32f, .46f, .025f);
            Ball(cloth,-.25f,.40f,0, .19f,.30f,.19f);
            Ball(cloth,.25f,.40f,0, .19f,.30f,.19f);
            Ball("skin",-.27f,.29f,-.04f, .13f,.14f,.13f);
            Ball("skin",.27f,.29f,-.04f, .13f,.14f,.13f);
            Ball("skin",0,.77f,0, .67f,.62f,.61f);
            Ball("hair",0,.91f,.055f, .70f,.42f,.61f);
            Ball("skin",-.34f,.75f,0, .11f,.16f,.12f);
            Ball("skin",.34f,.75f,0, .11f,.16f,.12f);
            foreach (float x in new[] { -.135f, .135f })
            {
                Ball("eyes",x,.77f,-.272f, .105f,.17f,.07f);
                Ball("shine",x-.018f,.81f,-.307f, .035f,.045f,.025f);
                Ball("blush",x*1.55f,.68f,-.235f, .11f,.055f,.045f);
            }
            Ball("skin",0,.71f,-.306f,.07f,.07f,.07f);
            Ball("brown",0,.635f,-.258f,.095f,.026f,.035f);
            Ball("hair",-.20f,.94f,-.20f,.21f,.16f,.14f);
            Ball("hair",-.04f,.97f,-.22f,.19f,.13f,.13f);
            Ball("hair",.15f,.98f,-.18f,.18f,.12f,.15f);
            if (role == "king" || role == "queen" || role == "general")
            {
                Disc("gold", 1.04f, .50f, .055f);
                for (int i=0;i<5;i++)
                {
                    float a = i * Mathf.PI * 2 / 5;
                    float x = Mathf.Sin(a)*.19f, z = Mathf.Cos(a)*.19f;
                    Box("gold",x,1.14f,z,.085f,.19f,.085f,20);
                    Ball(cloth,x,1.23f,z,.09f,.09f,.09f);
                }
            }
            else if (role == "rook")
            {
                Disc("silver",1.06f,.55f,.07f);
                for(int i=0;i<5;i++)
                {
                    float a=i*Mathf.PI*2/5;
                    Box("silver",Mathf.Sin(a)*.21f,1.17f,Mathf.Cos(a)*.21f,.13f,.16f,.13f);
                }
            }
            else if (role == "bishop")
            {
                Part("ivory", PrimitiveType.Cube, new Vector3(0,1.10f,0),
                    new Vector3(.29f,.35f,.25f), new Vector3(0,0,45));
                Ball("gold",0,1.29f,0,.11f,.11f,.11f);
            }
            else if (role == "knight" || role == "horse")
            {
                Ball("brown",0,1.10f,.03f,.36f,.30f,.32f);
                Ball("ivory",0,1.12f,-.15f,.27f,.26f,.37f);
                Box("brown",-.11f,1.27f,-.03f,.085f,.17f,.08f,-12);
                Box("brown",.11f,1.27f,-.03f,.085f,.17f,.08f,12);
            }
            else if (role == "elephant")
            {
                Ball("silver",-.27f,.98f,0,.24f,.29f,.14f);
                Ball("silver",.27f,.98f,0,.24f,.29f,.14f);
                Ball("silver",0,1.04f,-.26f,.15f,.28f,.16f);
            }
            else if (role == "advisor")
            {
                Disc(cloth,1.08f,.46f,.07f);
                Ball("gold",0,1.18f,0,.14f,.15f,.14f);
                for (int i=-2;i<=2;i++)
                    Box("ivory",.34f+i*.035f,.51f,-.12f,.055f,.23f,.035f,-i*14);
            }
            else if (role == "chariot")
            {
                Disc("gold",1.06f,.49f,.04f);
                Box(cloth,0,1.16f,0,.34f,.16f,.32f);
                Ball("gold",0,1.26f,0,.13f,.13f,.13f);
                foreach (float x in new[] { -.36f, .36f })
                {
                    Ball("gold",x,.33f,0,.13f,.25f,.25f);
                    Ball("brown",x*1.13f,.33f,0,.09f,.12f,.12f);
                }
            }
            else if (role == "cannon")
            {
                Disc("gold",1.04f,.48f,.04f);
                Part("silver",PrimitiveType.Cylinder,new Vector3(0,1.15f,0),
                    new Vector3(.18f,.22f,.18f),new Vector3(0,0,90));
            }
            else
            {
                Ball(cloth,0,1.04f,.015f,.51f,.25f,.47f);
                Disc("gold",1.02f,.49f,.025f);
            }
            var meshes = new List<CombineInstance>();
            var materials = new List<Material>();
            var intermediates = new List<Mesh>();
            foreach (var entry in Parts)
            {
                var mesh = new Mesh();
                mesh.CombineMeshes(entry.Value.ToArray(), true, true);
                intermediates.Add(mesh);
                meshes.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
                materials.Add(Materials[entry.Key]);
            }
            var combined = new Mesh { name = name };
            combined.CombineMeshes(meshes.ToArray(), false, false);
            combined.RecalculateBounds();
            foreach (var mesh in intermediates) Object.DestroyImmediate(mesh);
            string meshPath = Source + "/Meshes/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(combined, existing);
                Object.DestroyImmediate(combined);
                combined = existing;
                EditorUtility.SetDirty(combined);
            }
            else AssetDatabase.CreateAsset(combined, meshPath);
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = combined;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            PrefabUtility.SaveAsPrefabAsset(go, Models + "/" + name + ".prefab");
            Object.DestroyImmediate(go);
        }
    }
}
