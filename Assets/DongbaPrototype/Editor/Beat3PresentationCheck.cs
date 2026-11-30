using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Ivan.Puzzle;
using Ivan.Diorama;
namespace DongbaPrototype {
[InitializeOnLoad] public static class Beat3PresentationCheck {
 static Beat3PresentationCheck(){EditorApplication.playModeStateChanged+=Changed;}
 public static void Run(){EditorSceneManager.OpenScene("Assets/Ivan/Scenes/Beat_3 Fox 1.unity");SessionState.SetBool("Beat3Probe",true);EditorApplication.isPlaying=true;}
 static void Changed(PlayModeStateChange state){if(state!=PlayModeStateChange.EnteredPlayMode||!SessionState.GetBool("Beat3Probe",false))return;SessionState.SetBool("Beat3Probe",false);EditorApplication.playModeStateChanged-=Changed;new GameObject("Focused Beat3 presentation check").AddComponent<Beat3PresentationRunner>();}
}
public class Beat3PresentationRunner:MonoBehaviour {
 IEnumerator Start(){
  yield return new WaitForSeconds(1);var native=Camera.main;var actor=FindFirstObjectByType<DioramaPlayerController>();
  var body=actor.GetComponent<Rigidbody>();body.position=new Vector3(-92.5f,0,0);body.transform.position=body.position;actor.SetStageMovementLock(true);Physics.SyncTransforms();
  foreach(var s in FindObjectsByType<Ivan.Scroll.StorySequencePlayer>(FindObjectsSortMode.None))s.enabled=false;
  DialogueDisplay.Instance?.HideDialogue();FindFirstObjectByType<Beat3Puzzle>().StartPuzzle();
  var eyes=new GameObject("Test eyes").AddComponent<Camera>();eyes.transform.position=new Vector3(0,46,-55);eyes.transform.LookAt(new Vector3(0,2,0));eyes.fieldOfView=63;eyes.cullingMask=1<<30;eyes.clearFlags=CameraClearFlags.SolidColor;eyes.backgroundColor=Color.black;
  var stage=new GameObject("Test MR stage").AddComponent<MRPuzzleStage>();UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(stage.gameObject,UnityEngine.SceneManagement.SceneManager.CreateScene("Presentation mirrors"));
  stage.Initialize(actor.gameObject.scene,native,eyes,new Vector3(0,14,20),80,50);stage.SetAlpha(1);stage.Ready=true;
  yield return new WaitForSeconds(2);
  string folder="Verification/beat3-presentation";Directory.CreateDirectory(folder);var log=new StringBuilder();
  foreach(var t in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   log.AppendLine(t.name+" type="+t.GetType()+" pos="+t.transform.position+" color="+t.color+" active="+t.isActiveAndEnabled+" size="+t.fontSize+" char="+t.textInfo.characterCount+" bounds="+t.bounds+" viewport="+eyes.WorldToViewportPoint(t.transform.position));
   foreach(var g in t.GetComponentsInParent<CanvasGroup>(true))log.AppendLine("  group "+g.name+" "+g.alpha);
   var rr=t.GetComponent<Renderer>();if(rr!=null)log.AppendLine("  render "+rr.forceRenderingOff+" bounds="+rr.bounds);
  }
  File.WriteAllText(folder+"/text-state.txt",log.ToString());
  var rt=RenderTexture.GetTemporary(1600,1000,24);eyes.targetTexture=rt;eyes.Render();RenderTexture.active=rt;var image=new Texture2D(1600,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,1000),0,0);image.Apply();File.WriteAllBytes(folder+"/mr-question.png",image.EncodeToPNG());RenderTexture.active=null;eyes.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Destroy(image);EditorApplication.Exit(0);
 }
}
}
