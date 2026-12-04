using UnityEngine;
using UnityEngine.UI;

namespace DongbaPrototype { public partial class ObliqueForest {
    // Reuse the established fixed upright paper side. Never reparent to the HMD.
    internal Transform EndingReadingSurface=>forestCanvas.transform;
    internal void PrimeEndingController(bool a,bool trigger){
        xrJumpHeld=a;xrAttackHeld=trigger;
    }
    internal void StyleEndingReadingSurface(Transform root){
        EnsureXRNotes();
        foreach(var label in root.GetComponentsInChildren<Text>(true)){
            if(label.name=="Page caption"||label.name=="Row number"){label.gameObject.SetActive(false);continue;}
            int size=Mathf.Max(24,label.fontSize);
            XRReadingText(label,size);
            if(label.name=="Heading"||label.name=="Tale title")XRHeadingText(label,size);
            // The story leaf has narrower fields than the desktop menu.
            if(label.name=="Current chapter")label.rectTransform.sizeDelta=new Vector2(212,58);
            if(label.name=="Cultural context"){
                label.rectTransform.anchoredPosition=new Vector2(28,-554);
                label.rectTransform.sizeDelta=new Vector2(292,84);
            }
        }
        XRStyleGraphics(root);
    }
}}
