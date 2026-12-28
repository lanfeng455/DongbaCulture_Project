using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DongbaPrototype {
public sealed partial class DongbaInterface {
    const string WindowWidthKey="Dongba.Display.Width.Window", FullWidthKey="Dongba.Display.Width.Full", WebWidthKey="Dongba.Display.Width.Web";
    static readonly int[] PresetWidths={960,1280,1600,1920,2560};
    int webWidth,lastWebRequest=int.MinValue;
    Text resolutionValue;
    string WidthKey=>BrowserPlayer?WebWidthKey:borderlessFullscreen?FullWidthKey:WindowWidthKey;
    static Vector2Int DesktopSize(){
        return new Vector2Int(Mathf.Max(1,Display.main.systemWidth),Mathf.Max(1,Display.main.systemHeight));
    }
    bool Fits(int width){
        if(BrowserPlayer)return true;
        var size=DesktopSize();
        return width<=size.x&&width*9/16<=size.y;
    }
    int PreferredWidth(){
        int saved=PlayerPrefs.GetInt(WidthKey,0);
        if(saved==-1&&BrowserPlayer)return -1;
        return System.Array.IndexOf(PresetWidths,saved)>=0&&Fits(saved)?saved:0;
    }
    Vector2Int DesktopPixels(){
        var size=DesktopSize();
        int w=PreferredWidth();
        if(w>0)return new Vector2Int(w,w*9/16);
        if(borderlessFullscreen)return size;
        int units=Mathf.Max(1,Mathf.Min(80,size.x/16,size.y/9));
        return new Vector2Int(16*units,9*units);
    }
    void BuildResolution(int y){
        var title=DongbaUIStyle.Label("Resolution label",menuPage,Choose("Resolution","分辨率"),new Vector2(58,-y),new Vector2(180,50),24);
        title.alignment=TextAnchor.MiddleLeft;
        resolutionValue=DongbaUIStyle.Label("Resolution value",menuPage,"",new Vector2(280,-y),new Vector2(227,50),24);
        resolutionValue.alignment=TextAnchor.MiddleCenter;
        void Arrow(int x,int step){
            var btn=DongbaUIStyle.Button(menuPage,step<0?"‹":"›",new Vector2(x,-y),new Vector2(62,50),()=>StepResolution(step));
            btn.name=step<0?"Resolution previous":"Resolution next";
            var t=btn.GetComponentInChildren<Text>();t.alignment=TextAnchor.MiddleCenter;t.fontSize=30;
            t.rectTransform.anchoredPosition=new Vector2(0,-4);t.rectTransform.sizeDelta=new Vector2(62,42);
        }
        Arrow(214,-1);Arrow(510,1);
        RefreshResolution();
    }
    void RefreshResolution(){
        if(resolutionValue==null)return;
        int w=PreferredWidth();
        resolutionValue.text=w==-1?Choose("Native","原生"):w==0?
            (BrowserPlayer?Choose("Auto","自动"):Choose("Default","默认")):w+" × "+(w*9/16);
    }
    void StepResolution(int delta){
        var choices=new List<int>{0};
        foreach(int w in PresetWidths)if(Fits(w))choices.Add(w);
        if(BrowserPlayer)choices.Add(-1);
        int index=choices.IndexOf(PreferredWidth());
        int width=choices[(index+delta+choices.Count)%choices.Count];
        PlayerPrefs.SetInt(WidthKey,width);PlayerPrefs.Save();
        if(BrowserPlayer){webWidth=width;UpdateWebResolution();}
        else ApplyDisplayMode(borderlessFullscreen,false);
        RefreshResolution();
    }
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void ForestSetRenderWidth(int width);
#endif
    void UpdateWebResolution(){
#if UNITY_WEBGL && !UNITY_EDITOR
        // Auto preserves lettering at native density on reading surfaces.
        // Only gameplay can downshift, and manual settings always take priority.
        int requested=webWidth==0&&(onTitle||page!=Page.None||loading)?-1:webWidth;
        if(lastWebRequest!=requested){ForestSetRenderWidth(requested);lastWebRequest=requested;}
#endif
    }
}
}
