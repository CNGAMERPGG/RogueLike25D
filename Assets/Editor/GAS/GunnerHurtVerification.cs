using System;using System.IO;using UnityEngine;using UnityEditor;using System.Collections.Generic;
namespace RogueLike25D.Editor
{
    public static class GunnerHurtVerification
    {
        public static void Run()
        {
            var checks=new List<string>();var root=new GameObject("Boss hurt-volume fixture");
            try
            {
                var actor=root.AddComponent<GAS.AbilitySystemComponent>();var body=root.AddComponent<CharacterController>();body.radius=2.5f;body.height=5.2f;body.center=Vector3.up*2.6f;Physics.SyncTransforms();
                void Check(bool ok,string text){if(!ok)throw new Exception(text);checks.Add(text);}
                Check(GAS.CombatHurtVolume.Circle(actor,Vector3.right*4,2),"Boss body edge overlaps even when root is outside blast");
                Check(!GAS.CombatHurtVolume.Circle(actor,Vector3.right*4.6f,2),"outside Boss body is not damaged");
                Check(Mathf.Abs(GAS.CombatHurtVolume.DistanceXZ(actor,Vector3.right*4)-1.5f)<.001f,"distance measures physical edge");
                root.transform.localScale=Vector3.one*2;Physics.SyncTransforms();Check(GAS.CombatHurtVolume.Circle(actor,Vector3.right*6,1.1f),"scaled Boss body participates");root.transform.localScale=Vector3.one;
                body.enabled=false;Check(!GAS.CombatHurtVolume.Circle(actor,Vector3.zero,10),"disabled hurt bodies excluded");
                var child=new GameObject("Compound offset box");child.transform.SetParent(root.transform);child.transform.localPosition=Vector3.right*3;var box=child.AddComponent<BoxCollider>();box.size=new Vector3(2,4,2);Physics.SyncTransforms();
                Check(GAS.CombatHurtVolume.Circle(actor,Vector3.right*5,.99f)==false&&GAS.CombatHurtVolume.Circle(actor,Vector3.right*5,1.01f),"compound body uses collider offset and size");
                box.isTrigger=true;Check(!GAS.CombatHurtVolume.Circle(actor,Vector3.right*3,10),"trigger FX cannot become hurt volume");box.isTrigger=false;child.AddComponent<GAS.AbilitySystemComponent>();Check(!GAS.CombatHurtVolume.Circle(actor,Vector3.right*3,10),"nested actors are not counted in parent hurt volume");
                UnityEngine.Object.DestroyImmediate(child);body.enabled=true;Physics.SyncTransforms();
                Check(GAS.CombatHurtVolume.Sector(actor,Vector3.left*4,Vector3.right,2,60),"sector can reach large target body edge");
                Check(!GAS.CombatHurtVolume.Sector(actor,Vector3.left*4,Vector3.left,2,60),"rear target is excluded from forward sector");
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(-2,.8f,0);wall.transform.localScale=new Vector3(.2f,2,3);Physics.SyncTransforms();Check(!GAS.CombatHurtVolume.ClearTerrain(Vector3.left*4,Vector3.zero),"terrain occludes explosion");UnityEngine.Object.DestroyImmediate(wall);
                Directory.CreateDirectory("Verification");File.WriteAllText("Verification/gunner-hurt-result.json",JsonUtility.ToJson(new Result{passed=true,checks=checks.ToArray()},true));EditorApplication.Exit(0);
            }catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        [Serializable]private sealed class Result{public bool passed;public string[] checks;}
    }
}
