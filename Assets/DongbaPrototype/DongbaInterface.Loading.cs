using UnityEngine;
using UnityEngine.UI;
using static DongbaPrototype.DongbaUIStyle;

namespace DongbaPrototype {
public sealed partial class DongbaInterface {
    // Negative destinations are menu actions, never story checkpoint indices.
    const int ToTitle=-2, ToSandbox=-1;
    int loadingDestination;
    bool SpatialLoading=>page==Page.Loading&&forest!=null&&forest.XRTrackingControlsCamera;
    RectTransform walker, distantHills;
    readonly RectTransform[] inkDots=new RectTransform[3];
    float walkStarted;

    void ShowJourney(int destination){
        loadingDestination=destination;
        walkStarted=Time.unscaledTime;
        loading=true;
        Open(Page.Loading);
        Time.timeScale=1;
        AudioListener.pause=false;
    }

    void BuildJourney(RectTransform root,bool spatial){
        // One continuous sheet. Overscan hides the sliced paper edge on desktop.
        panel=Rect("Journey",root,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,new Vector2(1280,700));
        if(spatial){
            panel.anchorMin=panel.anchorMax=new Vector2(.5f,1);
            panel.anchoredPosition=new Vector2(0,-350);
            panel.localScale=Vector3.one*.77f;
            Plate(panel,Color.white);
        }else{
            var paper=Rect("Unbroken paper",root,Vector2.zero,Vector2.zero,new Vector2(-32,-32),Vector2.one*64);
            paper.anchorMax=Vector2.one;
            Plate(paper,Color.white);
            paper.SetAsFirstSibling();
        }

        var art=Resources.Load<ChapterLandscape>("ChapterLandscape");
        int n=loadingDestination;
        var top=new Vector2(0,1);
        var stamp=Rect("Vermilion seal",panel,top,top,new Vector2(70,-60),new Vector2(72,76));
        Plate(stamp,Accent);
        string[] marks={"I","II","III","IV","V","VI","VII","VIII"};
        if(n>=0&&n<marks.Length){
            var number=Label("Chapter number",stamp,marks[n],Vector2.zero,stamp.sizeDelta,26);
            number.alignment=TextAnchor.MiddleCenter;number.color=Color.white;Serif(number);
        }else if(art!=null)Picture(stamp,"Tree",art.pine,new Vector2(14,-10),new Vector2(44,56));
        string title=n==ToTitle?Choose("Forest of Glyphs","象形之森"):n==ToSandbox?Choose("Sandbox","沙盒森林"):DongbaStorySave.NodeName(n);
        var heading=Label("Heading",panel,title,new Vector2(166,-48),new Vector2(1060,95),48);
        heading.alignment=TextAnchor.MiddleLeft;Serif(heading);

        distantHills=Rect("Far ridge",panel,top,top,Vector2.zero,panel.sizeDelta);
        if(art!=null)PaintJourney(art,n);
        Stroke(panel,new Vector2(65,-548),new Vector2(1150,2),new Color(.35f,.23f,.12f,.42f));
        var caption=Label("Journey imprint",panel,Choose("FOREST OF GLYPHS","象形之森"),new Vector2(70,-575),new Vector2(490,65),20);
        caption.alignment=TextAnchor.MiddleLeft;caption.color=Muted;
        var status=Label("Loading",panel,Choose("Loading","加载中"),new Vector2(1052,-575),new Vector2(104,65),25);
        status.alignment=TextAnchor.MiddleCenter;
        walker=Rect("Gaolequ on foot",panel,top,new Vector2(.5f,0),Vector2.zero,Vector2.zero);
        Picture(walker,"Traveller",Glyph("player_glyph"),new Vector2(-45,82),new Vector2(112,82));
        for(int i=0;i<inkDots.Length;i++){
            // Use typographic dots so their edges stay round even on a large display.
            var dot=Label("Ink dot",panel,"•",Vector2.zero,new Vector2(32,60),30);
            dot.alignment=TextAnchor.MiddleCenter;dot.color=Accent;
            inkDots[i]=dot.rectTransform;
            inkDots[i].pivot=Vector2.one*.5f;
        }
        if(spatial)forest.StyleEndingReadingSurface(panel);
        AnimateJourney();
    }

    void PaintJourney(ChapterLandscape art,int n){
        var far=new Color(.41f,.32f,.20f,.21f);
        var middle=new Color(.38f,.29f,.18f,.48f);
        var trees=n==DongbaStorySave.RestorationNode?new Color(.29f,.38f,.15f):Ink;
        // Place by the foot of each glyph. Mirroring follows the characters'
        // stage directions, without modifying the source art.
        Image Place(Sprite sprite,float x,float y,float h,Color tint,bool flip=false,RectTransform layer=null){
            if(sprite==null)return null;
            float w=h*sprite.rect.width/sprite.rect.height;
            var image=Picture(layer!=null?layer:panel,sprite.name,sprite,new Vector2(x-w*.5f,h-y),new Vector2(w,h));
            image.color=tint;
            if(flip){image.rectTransform.pivot=new Vector2(.5f,1);image.rectTransform.anchoredPosition+=Vector2.right*w*.5f;image.rectTransform.localScale=new Vector3(-1,1,1);}
            return image;
        }
        void Hill(float x,float y,float h)=>Place(art.hill,x,y,h,far,false,distantHills);
        Hill(122,326,55);Hill(237,293,67);Hill(358,309,46);Hill(436,332,33);
        Hill(795,311,44);Hill(892,281,55);Hill(1012,253,77);Hill(1129,287,50);Hill(1204,318,33);
        Place(Glyph("story_sun"),678,227,52,new Color(1,1,1,.76f));
        Place(art.pine,103,445,101,middle);Place(art.pine,184,482,169,trees);
        Place(art.pine,312,408,74,middle);Place(art.pine,387,451,102,trees);
        Place(art.pine,887,423,83,middle);Place(art.pine,988,478,156,trees);
        Place(art.pine,1106,422,112,middle);Place(art.pine,1187,465,139,trees);
        switch(n){
            case 0:
                Place(Glyph("father_glyph"),569,456,123,Color.white);
                Place(Glyph("hearth_glyph"),655,469,38,Color.white);
                Place(Glyph("player_glyph"),766,456,109,Color.white);
                break;
            case 1:
                var white=Place(art.snake,558,416,98,Color.white);
                if(white!=null){
                    var edge=white.gameObject.AddComponent<Outline>();
                    edge.effectColor=new Color(.36f,.29f,.21f,.85f);edge.effectDistance=Vector2.one*1.6f;
                }
                Place(art.snake,726,475,98,Ink,true);
                break;
            case 2:Place(art.fox,640,450,120,Accent);break;
            case 3:
                Place(art.bear,499,467,90,Ink);Place(art.chestnut,640,436,153,new Color(.46f,.35f,.08f));
                Place(art.boar,780,467,90,Ink,true);break;
            case 4:
                Place(art.hill,642,389,100,middle);Place(art.hill,515,459,82,Ink);
                Place(art.hill,755,472,100,Ink);break;
            case 6:Place(Glyph("shu_glyph"),610,451,150,Color.white);Place(Glyph("hearth_glyph"),708,467,46,Color.white);break;
            case 5:Place(art.bird,640,451,171,Accent);break;
            default:
                Place(Glyph("home_glyph"),642,418,128,Color.white);
                Place(Glyph("hearth_glyph"),640,480,44,Color.white);break;
        }
    }

    void AnimateJourney(){
        if(walker==null)return;
        // A two-step paper puppet loop. No fake percentage or minimum wait.
        float t=Time.unscaledTime-walkStarted,phase=t*Mathf.PI*2f;
        float rock=Mathf.Sin(phase);
        walker.anchoredPosition=new Vector2(1009+rock*3,-637+Mathf.Abs(rock)*7);
        walker.localRotation=Quaternion.Euler(0,0,rock*7-2);
        distantHills.anchoredPosition=Vector2.left*(10*Mathf.Sin(.65f*t));
        for(int i=0;i<inkDots.Length;i++){
            float u=Mathf.Repeat(t*1.25f-i/3f,1);
            float pulse=u<.5f?Mathf.Sin(2*Mathf.PI*u):0;
            inkDots[i].anchoredPosition=new Vector2(1169+i*19,-609+pulse*8);
            inkDots[i].localScale=Vector3.one*(.68f+pulse*.45f);
        }
    }
}
}
