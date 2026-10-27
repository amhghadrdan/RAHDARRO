using System;
using System.Linq;
using EscapeWay.Infrastructure;
using UnityEditor;
using UnityEngine;
namespace EscapeWay.Editor
{
    public static class TowerProposalAssets
    {
        private const string Root="Assets/EscapeWay/Art/V04/TowerProposal/";
        public static GameObject Generate(VisualAssetCatalog catalog)
        {
            AssetDatabase.Refresh();var importer=(ModelImporter)AssetImporter.GetAtPath(Root+"TowerFoundation.fbx");
            importer.importAnimation=false;importer.importCameras=false;importer.importLights=false;importer.importNormals=ModelImporterNormals.Import;importer.SaveAndReimport();
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"TowerFoundation.fbx");
            var root=new GameObject("Arena_TowerProposal");var top=UnityEngine.Object.Instantiate(catalog.arena,root.transform);top.name="OriginalPlayableGrid";
            // Preserve the exact approved grid, remove only the old short lower shell.
            int index=0;
            foreach(var filter in top.GetComponentsInChildren<MeshFilter>())
            {
                var original=filter.sharedMesh;if(original==null)continue;
                var mesh=UnityEngine.Object.Instantiate(original);mesh.name="TowerTop_"+index;
                var vertices=mesh.vertices;
                for(int sub=0;sub<mesh.subMeshCount;sub++)
                {
                    var triangles=original.GetTriangles(sub);var keep=new System.Collections.Generic.List<int>();
                    for(int t=0;t<triangles.Length;t+=3)
                    {
                        var center=filter.transform.TransformPoint((vertices[triangles[t]]+vertices[triangles[t+1]]+vertices[triangles[t+2]])/3);
                        if(center.y>=-.10f && !filter.name.Contains("Steel") && !filter.name.Contains("Navy")){keep.Add(triangles[t]);keep.Add(triangles[t+1]);keep.Add(triangles[t+2]);}
                    }
                    mesh.SetTriangles(keep,sub);
                }
                string path=Root+"TowerTop_"+(index++)+".asset";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(existing==null){AssetDatabase.CreateAsset(mesh,path);filter.sharedMesh=mesh;}else{EditorUtility.CopySerialized(mesh,existing);UnityEngine.Object.DestroyImmediate(mesh);filter.sharedMesh=existing;}
            }
            var foundation=UnityEngine.Object.Instantiate(source,root.transform);foundation.name="StoneTowerFoundation";
            foreach(var renderer in foundation.GetComponentsInChildren<MeshRenderer>())
            {
                string name=renderer.name;string path=Root+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(material==null){material=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(material,path);}
                if(name.StartsWith("Tower_Stone_"))
                {
                    int row=int.Parse(name.Substring("Tower_Stone_".Length));float f=1-.65f*Mathf.Pow(row/8f,1.3f);
                    material.color=new Color(.115f*f,.19f*f,.27f*f);material.SetFloat("_Metallic",.06f);material.SetFloat("_Glossiness",.16f);
                }
                else if(name=="Tower_Cyan"){material.color=new Color(.05f,.65f,1);material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.02f,.55f,.95f));}
                else{material.color=new Color(.012f,.024f,.045f);material.SetFloat("_Glossiness",.05f);}
                EditorUtility.SetDirty(material);renderer.sharedMaterial=material;
            }
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,"Assets/EscapeWay/Prefabs/V04/Arena_TowerProposal.prefab");UnityEngine.Object.DestroyImmediate(root);AssetDatabase.SaveAssets();return prefab;
        }
    }
}
