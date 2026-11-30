using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace DongbaPrototype { public sealed partial class MRPuzzleStage {
    sealed class SpatialCanvas {
        public Canvas source,copy;public Transform parent;
        public Transform[] originalNodes,copyNodes;public TMP_Text[] originalText,copyText;
        public CanvasGroup[] originalGroups,copyGroups;public CanvasGroup fade;
    }
    readonly List<SpatialCanvas> spatialCanvases=new();
    public int SpatialCanvasCount=>spatialCanvases.Count;
    void RegisterSpatialCanvas(Canvas source){
        // Keep source transforms untouched: authored puzzle slots reference them.
        var parent=new GameObject(source.name+" / MR spatial canvas").transform;
        parent.SetParent(source.transform.parent!=null?Mirror(source.transform.parent):geometryRoot,false);
        var copy=Instantiate(source.gameObject,parent,false).GetComponent<Canvas>();
        copy.name=source.name+" / spatial copy";copy.renderMode=RenderMode.WorldSpace;copy.worldCamera=eyes;copy.enabled=true;
        var scaler=copy.GetComponent<CanvasScaler>();if(scaler!=null)scaler.enabled=false;
        var binding=new SpatialCanvas{source=source,copy=copy,parent=parent,
            originalNodes=source.GetComponentsInChildren<Transform>(true),copyNodes=copy.GetComponentsInChildren<Transform>(true),
            originalText=source.GetComponentsInChildren<TMP_Text>(true),copyText=copy.GetComponentsInChildren<TMP_Text>(true),
            originalGroups=source.GetComponentsInChildren<CanvasGroup>(true),copyGroups=copy.GetComponentsInChildren<CanvasGroup>(true),
            fade=parent.gameObject.AddComponent<CanvasGroup>()};
        foreach(var t in binding.copyNodes)t.gameObject.layer=30;
        foreach(var renderer in copy.GetComponentsInChildren<Renderer>(true))renderer.forceRenderingOff=false;
        source.enabled=false;spatialCanvases.Add(binding);
    }
    void UpdateSpatialCanvases(){
        foreach(var b in spatialCanvases){
            if(b.source==null||b.copy==null)continue;
            b.source.enabled=false;b.fade.alpha=stageAlpha;
            b.parent.gameObject.SetActive(stageAlpha>.001f&&(Source==null||Source.XRExperienceReady)&&b.source.gameObject.activeInHierarchy);
            for(int i=0;i<b.originalNodes.Length;i++){
                var src=b.originalNodes[i];var dst=b.copyNodes[i];
                dst.localPosition=src.localPosition;dst.localRotation=src.localRotation;dst.localScale=src.localScale;
                dst.gameObject.SetActive(src.gameObject.activeSelf);
                var srcGroup=src.GetComponent<CanvasGroup>();
                if(srcGroup!=null){var dstGroup=dst.GetComponent<CanvasGroup>();if(dstGroup==null)dstGroup=dst.gameObject.AddComponent<CanvasGroup>();dstGroup.alpha=srcGroup.alpha;dstGroup.ignoreParentGroups=srcGroup.ignoreParentGroups;}
            }
            for(int i=0;i<b.originalText.Length;i++){b.copyText[i].text=b.originalText[i].text;b.copyText[i].color=b.originalText[i].color;}
            for(int i=0;i<b.originalGroups.Length;i++)b.copyGroups[i].alpha=b.originalGroups[i].alpha;
        }
    }
}}
