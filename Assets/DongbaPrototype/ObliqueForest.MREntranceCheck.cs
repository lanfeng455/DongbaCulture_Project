#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
namespace DongbaPrototype {public partial class ObliqueForest {
    IEnumerator VerifyMREntrance(){
        const string folder="Verification/mr-entrance";Directory.CreateDirectory(folder);
        var log=new StringBuilder();bool good=true;
        void Check(bool ok,string text){good&=ok;log.AppendLine((ok?"PASS ":"FAIL ")+text);Debug.Log((ok?"PASS ":"FAIL ")+text);}
        var pico=FindFirstObjectByType<DongbaXR.DongbaPicoMR>();
        if(cam.TryGetComponent<UnityEngine.SpatialTracking.TrackedPoseDriver>(out var pose))pose.enabled=false;
        cam.stereoTargetEye=UnityEngine.StereoTargetEyeMask.None;cam.aspect=16f/9;
        pico.SimulateScanReadingForVerification();var menu=pico.ScanReadingFrameForVerification;
        Check(menu.IsChildOf(cam.transform)&&menu.gameObject.activeInHierarchy&&!pico.PlacementGuideOpenForVerification,"Menu attached to final tracked camera pose before placement");
        var local=menu.localPosition;
        foreach(var angle in new[]{new Vector3(0,85,0),new Vector3(35,-65,10),new Vector3(-20,170,0)}){
            cam.transform.localPosition+=new Vector3(.1f,.05f,-.1f);cam.transform.localRotation=Quaternion.Euler(angle);yield return null;
            Check(Vector3.Distance(menu.localPosition,local)<.0001f&&Quaternion.Angle(menu.rotation,cam.transform.rotation)<.001f,"No menu drift / reversed face at head angle "+angle);
        }
        foreach(var language in new[]{DongbaLocale.Chinese,DongbaLocale.English}){
            DongbaLanguage.Set(language,false);yield return null;Canvas.ForceUpdateCanvases();
            foreach(var t in menu.GetComponentsInChildren<Text>())Check(t.preferredHeight<=t.rectTransform.rect.height+1,"Menu text fits "+language+" / "+t.name);
            CaptureSceneToTexture(folder+"/menu-"+language+".png");
        }
        cam.transform.localPosition=new Vector3(0,1.2f,0);cam.transform.localRotation=Quaternion.Euler(40,0,0);
        var floor=new GameObject("Synthetic scanned table",typeof(BoxCollider));floor.layer=30;floor.transform.SetParent(pico.origin.transform,false);floor.transform.localPosition=new Vector3(0,0,1.5f);floor.GetComponent<BoxCollider>().size=new Vector3(5,.01f,5);Physics.SyncTransforms();
        pico.SimulateEntryButtonsForVerification(true,false,false);Check(!pico.PlacedForVerification,"Trigger cannot bypass mode confirmation");
        pico.SimulateEntryButtonsForVerification(false,false,true);Check(pico.startInSandbox,"X selects sandbox through shared input edge logic");
        pico.SimulateEntryButtonsForVerification(false,false,true);Check(pico.startInSandbox,"Holding X does not select another mode");
        pico.SimulateEntryButtonsForVerification(false,false,false);pico.SimulateEntryButtonsForVerification(false,false,true);Check(!pico.startInSandbox,"Release and repress X selects story");
        pico.SimulateEntryButtonsForVerification(false,false,false);
        pico.SimulateEntryButtonsForVerification(true,true,false);yield return null;
        Check(!pico.PlacedForVerification,"A plus trigger confirms mode without placing");
        pico.SimulateEntryButtonsForVerification(true,true,true);
        Check(!pico.PlacedForVerification&&!pico.startInSandbox,"Held trigger cannot place and X cannot switch mode during placement");
        Check(!menu.gameObject.activeInHierarchy&&pico.PlacementGuideForVerification.gameObject.activeInHierarchy,"A closes book and opens compact placement guide");
        var guide=pico.PlacementGuideForVerification;
        foreach(var language in new[]{DongbaLocale.Chinese,DongbaLocale.English}){
            DongbaLanguage.Set(language,false);pico.SimulateTargetForVerification(false);Canvas.ForceUpdateCanvases();
            Check(pico.MarkerVisibleForVerification,"Horizontal scanned surface provides visible placement circle");
            var cursor=GameObject.Find("PICO surface placement cursor")?.GetComponent<LineRenderer>();
            var ink=Resources.Load<Shader>("HeadsetPaperUI");
            Check(cursor!=null&&ink!=null&&ink.isSupported&&cursor.sharedMaterial!=null&&cursor.sharedMaterial.shader==ink,
                "Placement ring uses the bundled stereo shader, including when URP Unlit is stripped");
            foreach(var t in guide.GetComponentsInChildren<Text>())Check(t.preferredHeight<=t.rectTransform.rect.height+1,"Guide text fits "+language+" / "+t.name);
            CaptureSceneToTexture(folder+"/target-"+language+".png");
        }
        pico.SimulateEntryButtonsForVerification(false,false,false);
        cam.transform.localRotation=Quaternion.identity;pico.SimulateEntryButtonsForVerification(true,false,false);
        Check(!pico.PlacedForVerification&&!pico.MarkerVisibleForVerification,"No surface: trigger rejected, marker hidden");
        var copy=guide.Find("Where and which button")?.GetComponent<Text>();
        Check(copy!=null&&copy.text.Contains("No surface here yet")&&copy.preferredHeight<=copy.rectTransform.rect.height+1,
            "A missed trigger gives readable feedback");
        cam.transform.localRotation=Quaternion.Euler(40,0,0);pico.SimulateEntryButtonsForVerification(true,false,false);
        Check(!pico.PlacedForVerification,"A held trigger does not place on acquiring a surface");
        pico.SimulateEntryButtonsForVerification(false,false,false);pico.SimulateEntryButtonsForVerification(true,false,false);yield return null;
        Check(pico.PlacedForVerification&&XRExperienceReady&&!menu.gameObject.activeInHierarchy&&!guide.gameObject.activeInHierarchy,"Valid gaze plus trigger starts forest and hides all entrance UI");
        var anchor=xrReadingAnchor.position;cam.transform.localRotation*=Quaternion.Euler(0,30,0);yield return null;
        Check(Vector3.Distance(anchor,xrReadingAnchor.position)<.001f,"In-game task reading frame stays stage-fixed after entrance change");
        Destroy(floor);File.WriteAllText(folder+"/checks.txt",log.ToString());UnityEditor.EditorApplication.Exit(good?0:1);
    }
}}
#endif
