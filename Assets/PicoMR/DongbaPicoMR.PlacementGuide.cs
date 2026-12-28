using DongbaPrototype;
using UnityEngine;
using UnityEngine.UI;

namespace DongbaXR { public sealed partial class DongbaPicoMR {
    RectTransform placementGuide;
    Text placementGuideTitle,placementGuideCopy;
    Material placementMarkerInk;
    LineRenderer placementRing;
    float missedPlacementUntil;
    bool loggedFirstSurface;

    bool ProcessEntryButtons(bool trigger,bool start,bool chooseMode){
        ProcessModeChoice(chooseMode);
        bool confirm=trigger&&!triggerHeld;
        if(titleActive&&start&&!startHeld)StartCoroutine(BeginTitleTransition());
        if(!titleActive&&!placed&&start&&!startHeld){BeginSurfaceSelection();confirm=false;}
        triggerHeld=trigger;startHeld=start;return confirm;
    }
    void UpdateSurfaceTarget(bool tracked,bool confirm){
        marker.SetActive(false);
        if(titleActive||placed||!placementGuideOpen||!permission||!tracked)return;
        status=ScanPrompt;
        if(Physics.Raycast(xrCamera.transform.position,xrCamera.transform.forward,out var hit,8*worldUnitsPerMetre,1<<ScanLayer)&&Vector3.Dot(hit.normal,Vector3.up)>.9f){
            status=PlacePrompt;marker.SetActive(true);marker.transform.position=hit.point+Vector3.up*(.002f*worldUnitsPerMetre);
            if(!loggedFirstSurface){Debug.Log("[DongbaPICO] Horizontal surface acquired");loggedFirstSurface=true;}
            missedPlacementUntil=0;
            if(confirm)PlaceOnSurface(hit.point);
        }
        else if(confirm)missedPlacementUntil=Time.unscaledTime+2f;
    }
    void BeginSurfaceSelection(){
        if(titleActive||placed||!scanReadingAnchored)return;
        placementGuideOpen=true;
        // A chooses the mode; the trigger must be released and pressed again to place.
        RefreshPlacementMessage();
    }
    void BuildPlacementGuide(){
        var go=new GameObject("Place forest / gaze and trigger",typeof(RectTransform),typeof(Canvas));
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=xrCamera;canvas.sortingOrder=30000;
        placementGuide=(RectTransform)go.transform;placementGuide.SetParent(xrCamera.transform,false);
        placementGuide.localPosition=new Vector3(0,.285f,1.15f);placementGuide.localRotation=Quaternion.identity;
        placementGuide.localScale=Vector3.one*(.94f/900);placementGuide.sizeDelta=new Vector2(900,196);
        DongbaUIStyle.Plate(placementGuide,Color.white);
        placementGuideTitle=EntryText(placementGuide,"Placement step","",new Vector2(-414,83),new Vector2(828,48),30,true);
        placementGuideCopy=EntryText(placementGuide,"Where and which button","",new Vector2(-414,31),new Vector2(828,110),27);
        // Labels normally anchor to the upper-left; the coordinates above are centred.
        foreach(var t in new[]{placementGuideTitle,placementGuideCopy}){t.rectTransform.anchorMin=t.rectTransform.anchorMax=Vector2.one*.5f;}
        foreach(var tr in go.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=ScanLayer;
        foreach(var g in go.GetComponentsInChildren<Graphic>(true)){g.material=entryInk;g.raycastTarget=false;}
        go.SetActive(false);
    }
    void BuildPlacementMarker(){
        // The ring marks the centre, not a fake miniature footprint of the entire map.
        marker.GetComponent<MeshRenderer>().enabled=false;
        marker.transform.localScale=Vector3.one;
        // Reuse the bundled stereo paper shader. Android can strip unused URP Unlit.
        // Clone it so the cursor tint never changes the menu.
        placementMarkerInk=new Material(entryInk);
        placementMarkerInk.color=new Color(.42f,.26f,.12f);
        placementRing=marker.AddComponent<LineRenderer>();placementRing.sharedMaterial=placementMarkerInk;
        placementRing.useWorldSpace=false;placementRing.loop=true;placementRing.positionCount=64;
        placementRing.widthMultiplier=.006f*worldUnitsPerMetre;placementRing.numCornerVertices=3;
        for(int i=0;i<64;i++){float a=i*Mathf.PI*2/64;placementRing.SetPosition(i,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*.105f*worldUnitsPerMetre);}
        var dot=GameObject.CreatePrimitive(PrimitiveType.Sphere);dot.name="Forest centre";dot.layer=ScanLayer;dot.transform.SetParent(marker.transform,false);
        Destroy(dot.GetComponent<Collider>());dot.transform.localScale=Vector3.one*.012f*worldUnitsPerMetre;dot.GetComponent<MeshRenderer>().sharedMaterial=placementMarkerInk;
    }
    void RefreshPlacementGuide(){
        if(placementGuide==null)return;
        placementGuide.gameObject.SetActive(!titleActive&&!placed&&scanReadingAnchored&&placementGuideOpen);
        bool target=marker!=null&&marker.activeSelf;
        placementGuideTitle.text=DongbaInterface.Choose(target?"Place the forest here":"Choose a spot in your room",target?"森林将在圆圈中心展开":"选择森林的落点");
        string en,zh;
        if(status.Contains("denied")){en="Spatial access is off. Enable it in app permissions, then return.";zh="空间权限未开启。请在应用权限中允许空间访问后返回。";}
        else if(!permission){en="Allow spatial access when prompted. Then look at a clear floor or table.";zh="请允许空间访问，再看向空旷的地面或桌面。";}
        else if(target){en="Press RIGHT TRIGGER to place.\nLook elsewhere to move the circle.";zh="按右手扳机，放置森林。\n转动视线，可以移动地面圆圈。";}
        else if(Time.unscaledTime<missedPlacementUntil){en="No surface here yet. Slowly scan the floor or table.\nPress RIGHT TRIGGER when the circle appears.";zh="这里还没有识别到平面。请缓慢转头，扫过地面或桌面。\n看到圆圈后，再按右手扳机。";}
        else if(surfaces.Count==0){en="Scanning the room. Slowly look across a floor or table.\nPress RIGHT TRIGGER when the circle appears.";zh="正在扫描房间。请缓慢转头，扫过地面或桌面。\n看到圆圈后，按右手扳机放置。";}
        else {en="Look down at a clear floor or table until a circle appears.\nThen press RIGHT TRIGGER.";zh="低头看向空旷的地面或桌面，等待圆圈出现。\n再按右手扳机放置。";}
        placementGuideCopy.text=DongbaInterface.Choose(en,zh);
    }
#if UNITY_EDITOR
    public void SimulateEntryButtonsForVerification(bool trigger,bool start,bool chooseMode){permission=true;UpdateSurfaceTarget(true,ProcessEntryButtons(trigger,start,chooseMode));RefreshPlacementMessage();}
    public bool PlacedForVerification=>placed;
    public bool MarkerVisibleForVerification=>marker.activeSelf;
    public void SimulateTargetForVerification(bool confirm){permission=true;UpdateSurfaceTarget(true,confirm);RefreshPlacementMessage();}
    public bool PlacementGuideOpenForVerification=>placementGuideOpen;
    public Transform PlacementGuideForVerification=>placementGuide;
    public void SimulateEntryConfirmForVerification(){BeginSurfaceSelection();}
    public void SimulatePlacementHintForVerification(bool access,bool valid){permission=access;status=ScanPrompt;marker.SetActive(valid);RefreshPlacementMessage();}
#endif
}}
