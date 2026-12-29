using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DongbaPrototype {
// A single owner arbitrates menu input across the forest, reel and additive puzzle.
[DefaultExecutionOrder(-9000)]
public sealed partial class DongbaInterface : MonoBehaviour {
    public enum Page {None,Pause,Help,Settings,Restart,ReturnTitle,Quit,Ending,Loading,Chapters}
    public static DongbaInterface Instance {get;private set;}
    public static bool GameplayBlocked=>MemoryScroll.Reading||Instance!=null&&(Instance.page!=Page.None||Instance.onTitle||Time.frameCount<=Instance.consumeThroughFrame);
    public static bool EndingModalOpen=>Instance!=null&&Instance.page==Page.Ending;
    bool SpatialEnding=>page==Page.Ending&&forest!=null&&forest.XRTrackingControlsCamera;
    bool endingInputArmed;
#if UNITY_EDITOR
    internal bool endingControllerSimulation;
#endif
    float endingOpenedAt;
    public bool ModalOpen=>page!=Page.None;
    public Page CurrentPage=>page;
    public static string Choose(string en,string zh)=>DongbaLanguage.Chinese?zh:en;
    Canvas canvas;RectTransform safe,panel,menuPage;GameObject modal,titleMenu;Text volumeReadout;Slider volumeSlider;Button muteButton,displayModeButton;
    Page page,returnPage;bool onTitle,muted,loading,startStoryOnLoad,borderlessFullscreen=true;int consumeThroughFrame=-1;float savedTimeScale=1,masterVolume=1;
    public bool? PendingForestMode {get;private set;}
    bool Sandbox => forest!=null&&!forest.StoryModeEnabled;
    ObliqueForest forest;InkBloomTransition titleTransition;EventSystem ownedEventSystem;
    const string VolumeKey="Dongba.Audio.Master",MuteKey="Dongba.Audio.Muted",DisplayModeKey="Dongba.Display.Borderless";
    static bool BrowserPlayer=>Application.platform==RuntimePlatform.WebGLPlayer;
    static bool DesktopDisplayControl=>!BrowserPlayer&&!Application.isMobilePlatform&&!UnityEngine.XR.XRSettings.isDeviceActive;
    static bool HasCommandLineDisplayOverride(){
        foreach(var arg in System.Environment.GetCommandLineArgs()){
            if(arg.StartsWith("--")||arg=="-screen-fullscreen"||arg=="-screen-width"||arg=="-screen-height")return true;
        }
        return false;
    }
    void ApplyDisplayMode(bool borderless,bool save=true){
        borderlessFullscreen=borderless;
        if(!DesktopDisplayControl)return;
        var pixels=DesktopPixels();
        Screen.SetResolution(pixels.x,pixels.y,borderless?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
        if(save){PlayerPrefs.SetInt(DisplayModeKey,borderless?1:0);PlayerPrefs.Save();}
        RefreshDisplayModeLabel();RefreshResolution();
    }
    void RefreshDisplayModeLabel(){
        if(displayModeButton==null)return;
        var txt=displayModeButton.GetComponentInChildren<Text>();
        if(txt!=null)txt.text=borderlessFullscreen?Choose("Display: Borderless Fullscreen","显示模式：无边框全屏"):Choose("Display: Windowed","显示模式：窗口模式");
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatic(){Instance=null;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Boot(){if(Instance==null)new GameObject("Dongba interface / menus and input owner").AddComponent<DongbaInterface>();}
    void Awake(){
        if(Instance!=null){Destroy(gameObject);return;}Instance=this;DontDestroyOnLoad(gameObject);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        foreground=Application.isFocused || verificationLaunch;
#endif
        masterVolume=Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey,1));muted=PlayerPrefs.GetInt(MuteKey,0)!=0;ApplyVolume();
        borderlessFullscreen=PlayerPrefs.GetInt(DisplayModeKey,1)!=0;
        if(DesktopDisplayControl&&!Application.isEditor&&!HasCommandLineDisplayOverride())ApplyDisplayMode(borderlessFullscreen,false);
        if(DesktopDisplayControl&&!Application.isEditor&&HasCommandLineDisplayOverride())borderlessFullscreen=Screen.fullScreen;
        if(BrowserPlayer){webWidth=PreferredWidth();onTitle=SceneManager.GetActiveScene().name=="Title";UpdateWebResolution();}
        var root=new GameObject("Paper interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.transform.SetParent(transform,false);
        canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32700;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.matchWidthOrHeight=.5f;
        safe=DongbaUIStyle.Rect("Safe area",root.transform,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);safe.anchorMax=Vector2.one;
        SceneManager.sceneLoaded+=Loaded;DongbaLanguage.Changed+=RefreshLanguage;StartCoroutine(BindScene(SceneManager.GetActiveScene()));
    }
    void Loaded(Scene scene,LoadSceneMode mode){if(mode==LoadSceneMode.Single)StartCoroutine(BindScene(scene));}
    IEnumerator BindScene(Scene scene){
        yield return null;
        bool carryJourney=startStoryOnLoad&&page==Page.Loading;
        onTitle=scene.name=="Title";forest=null;if(!carryJourney){loading=false;Close(false);}EnsureEventSystem();
        if(titleMenu!=null)Destroy(titleMenu);
        if(onTitle){
            titleTransition=FindFirstObjectByType<InkBloomTransition>();
            if(titleTransition!=null){var old=titleTransition.GetComponent<Button>();if(old!=null){old.interactable=false;foreach(var graphic in old.GetComponentsInChildren<Graphic>())graphic.enabled=false;}}
            BuildTitleMenu();
        }else{
            // MR has its own scene name, but hosts the same live forest. Bind the
            // active component after scene initialization, not a PC-only scene label.
            forest=FindFirstObjectByType<ObliqueForest>();
            if(startStoryOnLoad&&forest!=null){startStoryOnLoad=false;bool story=PendingForestMode??true;forest.StartForestMode(story);PendingForestMode=null;if(story){if(pendingStoryChapter>=-1)yield return LoadStorySelection(pendingStoryChapter);else forest.BeginNewStorySave();}}
            if(carryJourney&&page==Page.Loading){loading=false;Close(false);}
        }
    }
    void EnsureEventSystem(){
        if(EventSystem.current!=null){if(ownedEventSystem!=null&&EventSystem.current!=ownedEventSystem)ownedEventSystem.gameObject.SetActive(false);return;}
        if(ownedEventSystem==null){var root=new GameObject("Menu EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));root.transform.SetParent(transform,false);ownedEventSystem=root.GetComponent<EventSystem>();}
        ownedEventSystem.gameObject.SetActive(true);
    }
    public void AttachForest(ObliqueForest value){forest=value;onTitle=false;}
    void Update(){
        UpdateWebResolution();
        var area=Screen.safeArea;safe.anchorMin=new Vector2(area.xMin/Screen.width,area.yMin/Screen.height);safe.anchorMax=new Vector2(area.xMax/Screen.width,area.yMax/Screen.height);
        if(panel!=null&&!SpatialEnding&&!SpatialLoading){float scale=Mathf.Min(1,(safe.rect.width-32)/panel.sizeDelta.x,(safe.rect.height-32)/panel.sizeDelta.y);panel.localScale=Vector3.one*Mathf.Max(.5f,scale);}
        if(loading){if(page==Page.Loading)AnimateJourney();return;}
        if(SpatialEnding){ReadEndingController();return;}
        var kb=Keyboard.current;if(kb==null)return;
        if(DesktopDisplayControl&&(kb.f11Key.wasPressedThisFrame||((kb.leftAltKey.isPressed||kb.rightAltKey.isPressed)&&kb.enterKey.wasPressedThisFrame))){
            ApplyDisplayMode(!borderlessFullscreen,true);return;
        }
        if(MemoryScroll.Reading){consumeThroughFrame=Time.frameCount+1;return;}
        // Browsers can consume Escape to leave fullscreen. M is the in-game fallback.
        if(kb.escapeKey.wasPressedThisFrame||(BrowserPlayer&&kb.mKey.wasPressedThisFrame)){
            if(page==Page.None&&forest!=null&&(forest.DismissNatureWelcome()||forest.CancelNatureEditor()))return;
            if(page!=Page.None)Back();else if(!onTitle)Open(Page.Pause);else if(!BrowserPlayer)Open(Page.Quit);
            return;
        }
        // Dialogue owns other gameplay keys; Escape remains the documented pause action.
        if(page==Page.None&&!onTitle&&DialogueAdvanceInput.GameplayInputBlocked)return;
        if(page!=Page.None){if(page==Page.Help&&kb.hKey.wasPressedThisFrame)Back();return;}
        if(onTitle)return;
        if(kb.rKey.wasPressedThisFrame){Open(Page.Restart);return;}
        if(kb.hKey.wasPressedThisFrame)Open(Page.Help);
    }
    void LateUpdate(){
        forest?.ObserveStoryCheckpoint();
        DongbaLanguageSwitch.Instance?.SetPresentationBlocked(this,true); // Language lives in Settings.
        if(forest!=null&&forest.isActiveAndEnabled&&forest.InterfaceEndingReady&&page==Page.None&&!loading){forest.AcknowledgeEndingInterface();Open(Page.Ending);}
    }
    public void Open(Page next){
        if(next==Page.None){Close();return;}if(loading&&next!=Page.Loading)return;
        if(page==Page.None)savedTimeScale=Time.timeScale;
        returnPage=page;page=next;
        ApplyModalPause();
        if(page==Page.Ending){endingInputArmed=false;endingOpenedAt=Time.unscaledTime;}
        consumeThroughFrame=Time.frameCount+1;BuildModal();
        if(titleMenu!=null)titleMenu.SetActive(false);
    }
    public void Close(bool focus=true){
        if(page!=Page.None){Time.timeScale=savedTimeScale;AudioListener.pause=false;}
        page=Page.None;if(modal!=null){modal.SetActive(false);Destroy(modal);}panel=null;
        consumeThroughFrame=Time.frameCount+1;if(titleMenu!=null)titleMenu.SetActive(onTitle&&!loading);
        if(focus&&onTitle&&titleMenu!=null)SelectFirst(titleMenu);else EventSystem.current?.SetSelectedGameObject(null);
    }
    public void Back(){
        if(page==Page.Loading)return;
        if(page==Page.Ending||page==Page.Pause){Close();return;}
        var next=returnPage;
        if(next==Page.None){Close();return;}
        if(next==Page.Settings||next==Page.Help||next==Page.Restart||next==Page.ReturnTitle||next==Page.Quit)next=onTitle?Page.None:Page.Pause;
        if(next==Page.None)Close();else{page=next;returnPage=Page.None;ApplyModalPause();BuildModal();}
    }
    void ApplyModalPause(){
        // Only the ending choice leaves the world and its audio alive.
        bool freeze=page!=Page.Ending;
        Time.timeScale=freeze?0:savedTimeScale;
        AudioListener.pause=freeze;
    }
    void ReadEndingController(){
#if UNITY_EDITOR
        if(endingControllerSimulation)return;
#endif
        var right=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(UnityEngine.XR.XRNode.RightHand);
        bool a=false,trigger=false;
        if(right.isValid){
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton,out a);
            right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.triggerButton,out trigger);
            if(right.TryGetFeatureValue(UnityEngine.XR.CommonUsages.trigger,out float pressure))trigger|=pressure>.65f;
        }
        ProcessEndingController(a,trigger,right.isValid&&forest.XRExperienceReady);
    }
    internal void ProcessEndingController(bool a,bool trigger,bool ready){
        // Keep the ordinary action edge state in sync before closing this modal.
        // Otherwise the same A/trigger press can become a jump/attack on resume.
        if(forest!=null)forest.PrimeEndingController(a,trigger);
        if(!SpatialEnding)return;
        if(!ready){endingInputArmed=false;return;}
        if(!a&&!trigger){if(Time.unscaledTime-endingOpenedAt>=.35f)endingInputArmed=true;return;}
        if(endingInputArmed){endingInputArmed=false;Close();}
    }
    void BuildTitleMenu(){
        var root=DongbaUIStyle.Rect("Story title actions",safe,new Vector2(.075f,.40f),new Vector2(0,.5f),Vector2.zero,new Vector2(350,430));titleMenu=root.gameObject;
        var intro=DongbaUIStyle.Label("Story title caption",root,Choose("ENTER THE FOREST","走入象形之森"),new Vector2(10,-2),new Vector2(330,28),16);intro.color=new Color(.92f,.86f,.73f);
        string[] names={Choose("New Game","新游戏"),Choose("Continue story","继续故事"),Choose("Chapters","章节"),"Sandbox Mode","Settings","Quit game"};
        // Web players return to the title through Pause. Closing a browser tab belongs to the browser.
        int actionCount=BrowserPlayer?names.Length-1:names.Length;
        for(int i=0;i<actionCount;i++){
            var leaf=DongbaUIStyle.Rect("Cut title leaf",root,new Vector2(0,1),new Vector2(0,1),new Vector2(i*3,-38-i*62),new Vector2(340-i*10,54));DongbaUIStyle.EdgeShadow(DongbaUIStyle.Plate(leaf,Color.white));
            int action=i;var button=DongbaUIStyle.Button(leaf,names[i],new Vector2(10,-2),new Vector2(316-i*10,48),()=>{if(action==0)BeginStory();else if(action==1)ContinueStory();else if(action==2)Open(Page.Chapters);else if(action==3)BeginSandbox();else Open(action==4?Page.Settings:Page.Quit);});
            if(i==1)button.interactable=DongbaStorySave.Available;
        }
        SelectFirst(root.gameObject);
    }
    public void BeginStory(){pendingStoryChapter=-2;if(DongbaStorySave.Available)Open(Page.Restart);else BeginMode(true);}
    public void BeginSandbox()=>BeginMode(false);
    void BeginMode(bool story,bool chapter=false){
        if(loading)return;Close(false);loading=true;PendingForestMode=story;startStoryOnLoad=true;consumeThroughFrame=Time.frameCount+2;if(titleMenu!=null)titleMenu.SetActive(false);
        if(chapter){ShowJourney(ChapterDestination(pendingStoryChapter));StartCoroutine(LoadSingle("ObliqueForest"));}
        else if(titleTransition!=null)titleTransition.BeginTransition();else StartCoroutine(LoadSingle("ObliqueForest"));
    }
    void BuildModal(){
        if(modal!=null){modal.SetActive(false);Destroy(modal);}volumeSlider=null;volumeReadout=null;muteButton=null;displayModeButton=null;
        bool spatial=SpatialEnding||SpatialLoading;
        var parent=spatial?forest.EndingReadingSurface:canvas.transform;
        var root=DongbaUIStyle.Rect(SpatialEnding?"PICO ending manuscript":SpatialLoading?"PICO journey":"Modal "+page,parent,Vector2.zero,Vector2.zero,Vector2.zero,Vector2.zero);root.anchorMax=Vector2.one;
        modal=root.gameObject;var shade=modal.AddComponent<Image>();
        shade.color=new Color(.12f,.095f,.065f,spatial?0:page==Page.Ending?.16f:page==Page.Loading?1:.62f);
        shade.raycastTarget=!spatial;
        if(page==Page.Loading){BuildJourney(root,spatial);return;}
        panel=DongbaUIStyle.OpenManuscript(root,"Open manuscript",Vector2.one*.5f,Vector2.zero,out var left,out menuPage);
        if(spatial){panel.anchorMin=panel.anchorMax=new Vector2(.5f,1);panel.anchoredPosition=new Vector2(0,-350);}
        BuildStoryLeaf(left);
        var small=DongbaUIStyle.Label("Page caption",menuPage,Choose("FOREST OF GLYPHS  /  DONGBA","象形之森  /  东巴"),new Vector2(38,-27),new Vector2(550,24),13);small.color=DongbaUIStyle.Muted;
        string title=page==Page.Chapters?Choose("Chapters","章节"):page==Page.Pause?"Paused":page==Page.Help?"Controls":page==Page.Settings?"Settings":page==Page.Restart?(Sandbox?"Restart the forest?":"Restart the story?"):page==Page.ReturnTitle?"Return to the title?":page==Page.Quit?"Quit game?":page==Page.Ending?(forest!=null&&forest.IsRestorationPreviewRun?Choose("Restoration preview","归来段预览"):Choose("The clearing lives again","林地重获生机")):"Opening the story…";
        var heading=DongbaUIStyle.Label("Heading",menuPage,title,new Vector2(36,-57),new Vector2(554,66),40);DongbaUIStyle.Serif(heading);
        DongbaUIStyle.Stroke(menuPage,new Vector2(36,-128),new Vector2(550,2),new Color(.33f,.23f,.13f,.55f));
        if(page==Page.Pause){
            MenuButton("Resume",147,()=>Close(),1);MenuButton(Choose("Chapters","章节"),205,()=>Open(Page.Chapters),2);MenuButton("Controls",263,()=>Open(Page.Help),3);MenuButton("Settings",321,()=>Open(Page.Settings),4);
            MenuButton(Sandbox?"Restart forest":"Restart story",379,()=>Open(Page.Restart),5);MenuButton("Return to title",437,()=>Open(Page.ReturnTitle),6);
            if(!BrowserPlayer)MenuButton("Quit game",495,()=>Open(Page.Quit),7);
            var foot=DongbaUIStyle.Label("Return key",menuPage,BrowserPlayer?Choose("M / ESC  ·  Resume","M / ESC  ·  继续游戏"):Choose("ESC  ·  Return to the forest","ESC  ·  回到故事"),new Vector2(54,-588),new Vector2(510,26),16);foot.color=DongbaUIStyle.Muted;
        }else if(page==Page.Chapters){BuildChapterChoices();
        }else if(page==Page.Help){
            bool puzzle=SceneManager.GetActiveScene().name=="Beat_2_Cleansing_Impurity";
            string[] keys={"WASD","SPACE","J","E",Choose("ANY KEY","任意键"),"TAB","F8",BrowserPlayer?"M / ESC":"ESC","H","R"};
            string[] en={"Move / Arrow keys","Jump",puzzle?"Attack":"Chop / attack",puzzle?"Interact with nearby objects":"Tend / replant / feed","Reveal / continue dialogue",puzzle?"—":"Expand / fold chapter note","Switch Chinese / English","Pause / back","Controls","Restart the story"};
            string[] zh={"移动 / 方向键","跳跃",puzzle?"攻击":"砍伐 / 攻击",puzzle?"与附近对象交互":"照料 / 补种 / 喂养","显示整句 / 继续对白",puzzle?"—":"展开 / 收起章签","切换中英文","暂停 / 返回","操作说明","重新开始故事"};
            // Forest-only permissions must not replace the teammate puzzles' own controls.
            if(forest!=null&&forest.isActiveAndEnabled&&(SceneManager.GetActiveScene().name=="ObliqueForest"||SceneManager.GetActiveScene().name=="DongbaPicoMR")){
                if(!forest.ForestCareAvailable){en[3]="Care unlocks on your return";zh[3]="归来后解锁培育修复";}
                if(forest.NeedsOpeningAxe){en[3]="Pick up the axe by the hearth";zh[3]="在火塘旁拿起斧头";en[2]="Pick up the axe first";zh[2]="先拿起斧头";}
                else if(!forest.ForestDamageAvailable){en[2]="Axe put away in this chapter";zh[2]="此阶段收起斧头";}
            }
            int row=0;for(int i=0;i<keys.Length;i++){
                if(puzzle&&keys[i]=="TAB")continue;
                if(Sandbox&&i==4){keys[i]="B / P";en[i]="Invite & arrange / Take photo";zh[i]="邀万物入画 / 林间留影（拍照）";}
                if(Sandbox&&i==5){en[i]="Expand / fold forest note";zh[i]="展开 / 收起林间札记";}
                if(Sandbox&&i==9){en[i]="Restart the forest";zh[i]="重新开始森林";}
                var badge=DongbaUIStyle.Rect("Key "+keys[i],menuPage,new Vector2(0,1),new Vector2(0,1),new Vector2(40,-153-row*39),new Vector2(86,34));DongbaUIStyle.Plate(badge,new Color(.88f,.85f,.77f));
                var key=DongbaUIStyle.Label("Key text",badge,keys[i],new Vector2(4,-4),new Vector2(78,26),16);key.alignment=TextAnchor.MiddleCenter;key.color=DongbaUIStyle.Accent;
                DongbaUIStyle.Label("Control action",menuPage,Choose(en[i],zh[i]),new Vector2(146,-156-row*39),new Vector2(436,34),22);row++;
            }
            MenuButton("Back",566,Back);
        }else if(page==Page.Settings){
            DongbaUIStyle.Label("Volume label",menuPage,"Master volume",new Vector2(40,-161),new Vector2(310,36),24);
            volumeReadout=DongbaUIStyle.Label("Volume value",menuPage,"",new Vector2(405,-161),new Vector2(143,36),22);volumeReadout.alignment=TextAnchor.MiddleRight;
            BuildVolumeSlider();muteButton=MenuButton("Mute",260,()=>{muted=!muted;ApplyVolume();RefreshVolume();});
            var language=MenuButton("Language / 语言",315,()=>DongbaLanguage.Set(DongbaLanguage.Chinese?DongbaLocale.English:DongbaLocale.Chinese));language.GetComponentInChildren<Text>().text=Choose("Language: English","语言：简体中文");
            if(DesktopDisplayControl){
                displayModeButton=MenuButton("Display mode",370,()=>ApplyDisplayMode(!borderlessFullscreen,true));
                RefreshDisplayModeLabel();
            }
            if(BrowserPlayer||DesktopDisplayControl)BuildResolution(BrowserPlayer?380:427);
            var hint=DongbaUIStyle.Label("Audio scope",menuPage,BrowserPlayer?Choose("Auto keeps menus sharp and adapts during play. Choose Native for full detail.","自动模式优先保持菜单清晰。选「原生」可在游玩时也保留屏幕细节。"):DesktopDisplayControl?Choose("F11 / Alt+Enter toggles borderless fullscreen. Settings are saved locally.","F11 / Alt+Enter 可随时切换无边框全屏与窗口模式，设置自动保存。"):"Controls all game audio. Settings are saved on this computer.",new Vector2(54,-492),new Vector2(510,58),17);hint.color=DongbaUIStyle.Muted;
            MenuButton("Back",566,Back);RefreshVolume();
        }else if(page==Page.Ending){
            DongbaUIStyle.Label("Ending",menuPage,forest!=null&&forest.IsRestorationPreviewRun?Choose("This preview ends here.\nStay a while and care for the forest.","归来段预览到此结束。\n你可以留在林中，继续照料自然。"):Choose("Life has returned to the clearing.\nThe forest is still yours to care for.","林地重新有了生机。\n这片森林，仍等着你去照料。"),new Vector2(40,-163),new Vector2(540,150),28);
            MenuButton(Choose("Stay in the forest","留在林中"),358,()=>Close(),1);
            if(spatial){
                var prompt=DongbaUIStyle.Label("Continue controls",menuPage,Choose("A / Right trigger\nContinue exploring","A / 右扳机\n继续在林中活动"),new Vector2(48,-440),new Vector2(530,104),28);
                prompt.color=DongbaUIStyle.Accent;
            }else MenuButton("Return to title",438,()=>Open(Page.ReturnTitle),2);
        }else if(page!=Page.Loading){
            string warning=page==Page.Restart?(Sandbox?"Reset the forest, animals and ecology to their initial state. This run will be lost.":"Return to the opening by the hearth. All progress in this run will be lost."):onTitle?"Close the game?":Choose("Story resumes from the last chapter entrance. Your sandbox is saved separately.","故事将从最近的章节入口继续，沙盒布置单独保存。");
            DongbaUIStyle.Label("Consequence",menuPage,warning,new Vector2(40,-174),new Vector2(540,160),25);
            MenuButton("Cancel",389,Back,1);MenuButton("Confirm",465,Confirm,2);
        }
        if(spatial)forest.StyleEndingReadingSurface(modal.transform);
        EnsureEventSystem();SelectFirst(modal);
    }
    internal void BuildStoryLeaf(RectTransform leaf,ObliqueForest source=null){
        var viewForest=source!=null?source:forest;bool viewSandbox=viewForest!=null&&!viewForest.StoryModeEnabled;
        string chapter=viewForest!=null?viewForest.InterfaceChapter:Choose("THE HUNT","入林");
        var tag=DongbaUIStyle.Rect("Chapter ribbon",leaf,new Vector2(0,1),new Vector2(0,1),new Vector2(34,8),new Vector2(48,100));DongbaUIStyle.Plate(tag,DongbaUIStyle.Accent);
        var numeral=DongbaUIStyle.Label("Chapter number",tag,viewForest!=null?viewForest.InterfaceChapterNumber:"I",new Vector2(4,-26),new Vector2(40,44),28);numeral.color=new Color(.98f,.94f,.82f);numeral.alignment=TextAnchor.MiddleCenter;DongbaUIStyle.Serif(numeral);
        var part=DongbaUIStyle.Label("Current chapter",leaf,chapter,new Vector2(102,-40),new Vector2(212,35),18);part.color=DongbaUIStyle.Accent;
        var name=DongbaUIStyle.Label("Tale title",leaf,(viewSandbox?Choose("A living\nforest","林间生息"):Choose("The Father\nand Son","父与子")),new Vector2(38,-126),new Vector2(278,103),32);DongbaUIStyle.Serif(name);
        DongbaUIStyle.Picture(leaf,"Gaolequ / actual game glyph",DongbaUIStyle.Glyph("player_glyph"),new Vector2(55,-262),new Vector2(180,202));
        if(viewForest==null||viewForest.InterfaceFatherPresent)DongbaUIStyle.Picture(leaf,"Father / actual game glyph",viewForest!=null?viewForest.InterfaceFatherSprite:DongbaUIStyle.Glyph("father_glyph"),new Vector2(204,-327),new Vector2(78,133));
        DongbaUIStyle.Stroke(leaf,new Vector2(48,-483),new Vector2(245,2),new Color(.3f,.2f,.1f,.42f));
        if(!viewSandbox)DongbaUIStyle.Picture(leaf,"Hearth / existing glyph",DongbaUIStyle.Glyph("hearth_glyph"),new Vector2(129,-505),new Vector2(68,42));
        var caption=DongbaUIStyle.Label("Cultural context",leaf,(viewSandbox?Choose("EXPLORE · CARE · RESTORE","探索 · 照料 · 恢复"):Choose("A NAXI TALE","纳西故事")),new Vector2(38,-585),new Vector2(275,30),15);caption.alignment=TextAnchor.MiddleCenter;caption.color=DongbaUIStyle.Muted;
    }
    Button MenuButton(string text,float y,UnityEngine.Events.UnityAction action,int number=0)=>DongbaUIStyle.Button(menuPage,text,new Vector2(36,-y),new Vector2(548,52),action,number);
    void BuildVolumeSlider(){
        var rect=DongbaUIStyle.Rect("Volume slider",menuPage,new Vector2(0,1),new Vector2(0,1),new Vector2(40,-218),new Vector2(548,34));
        var hit=rect.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;
        volumeSlider=rect.gameObject.AddComponent<Slider>();var track=DongbaUIStyle.Rect("Track",rect,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,new Vector2(520,6));DongbaUIStyle.Plate(track,new Color(.5f,.4f,.3f,.35f));
        var slideArea=DongbaUIStyle.Rect("Handle area",rect,Vector2.zero,Vector2.zero,new Vector2(12,0),new Vector2(-24,0));slideArea.anchorMax=Vector2.one;
        var handle=DongbaUIStyle.Rect("Handle",slideArea,Vector2.one*.5f,Vector2.one*.5f,Vector2.zero,new Vector2(22,25));var image=DongbaUIStyle.Plate(handle,DongbaUIStyle.Accent,true);
        volumeSlider.handleRect=handle;volumeSlider.targetGraphic=image;volumeSlider.minValue=0;volumeSlider.maxValue=1;volumeSlider.SetValueWithoutNotify(masterVolume);
        volumeSlider.onValueChanged.AddListener(value=>{masterVolume=value;ApplyVolume();RefreshVolume();});
    }
    // Losing focus is temporary. Never save that silence as a player preference.
    static bool HasFlag(string flag)=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),flag)>=0;
    static readonly bool silentRun=HasFlag("--silent-check");
    internal static float OutputLevel(bool focused,bool mute,float level,bool silent)=>
        !focused || mute || silent ? 0f : level;
    bool foreground=true;
    void RefreshOutput(){AudioListener.volume=OutputLevel(foreground,muted,masterVolume,silentRun);}
    void ApplyVolume(){RefreshOutput();PlayerPrefs.SetFloat(VolumeKey,masterVolume);PlayerPrefs.SetInt(MuteKey,muted?1:0);}
    void RefreshVolume(){if(volumeReadout!=null)volumeReadout.text=muted||masterVolume<=0?Choose("Muted","已静音"):Mathf.RoundToInt(masterVolume*100)+"%";if(muteButton!=null)muteButton.GetComponentInChildren<Text>().text=muted?"Unmute":"Mute";}
    void RefreshLanguage(){
        string selected=EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject!=null?EventSystem.current.currentSelectedGameObject.name:null;
        if(page!=Page.None)BuildModal();
        if(onTitle&&titleMenu!=null){Destroy(titleMenu);BuildTitleMenu();titleMenu.SetActive(page==Page.None);}
        if(modal!=null&&selected!=null)foreach(var item in modal.GetComponentsInChildren<Selectable>())if(item.name==selected){EventSystem.current?.SetSelectedGameObject(item.gameObject);break;}
    }
    void SelectFirst(GameObject root){foreach(var first in root.GetComponentsInChildren<Selectable>())if(first.IsActive()&&first.IsInteractable()){EventSystem.current?.SetSelectedGameObject(first.gameObject);break;}}
    public void Confirm(){if(page==Page.Quit){forest?.SaveSandboxNow();PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
        return;}if(page==Page.Restart||page==Page.ReturnTitle)StartCoroutine(Navigate(page==Page.Restart));}
    IEnumerator Navigate(bool restart){
        bool story=forest==null||forest.StoryModeEnabled;
        if(restart){if(story)DongbaStorySave.Clear();else if(forest!=null)forest.ForgetSandboxSession();else ObliqueForest.ClearSandboxSave();}else forest?.SaveSandboxNow();
        if(restart&&onTitle){pendingStoryChapter=-2;BeginMode(true);yield break;}
        Close(false);ShowJourney(!restart?ToTitle:story?0:ToSandbox);yield return null;
        var host=FindFirstObjectByType<ReelPortalHost>();
        if(host!=null){yield return host.LeaveForInterface();Destroy(host.gameObject);}
        if(restart&&forest!=null&&forest.isActiveAndEnabled){forest.RestartFromInterface();if(story)forest.BeginNewStorySave();loading=false;Close();Time.timeScale=1;yield break;}
        startStoryOnLoad=restart;if(restart)PendingForestMode=forest==null||forest.StoryModeEnabled;yield return LoadSingle(restart?"ObliqueForest":"Title");
    }
    IEnumerator LoadSingle(string name){
        // Title owns an EventSystem; release our forest fallback before its OnEnable.
        if(ownedEventSystem!=null)ownedEventSystem.gameObject.SetActive(false);
        var operation=SceneManager.LoadSceneAsync(name);while(operation!=null&&!operation.isDone)yield return null;
    }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    void OnApplicationFocus(bool focused){
        if(Instance!=this)return;
        foreground=focused || verificationLaunch;
        RefreshOutput();
    }
    // Only explicit sound and volume-control checks need an active mix without focus.
    static readonly bool verificationLaunch=HasFlag("--score-check") || HasFlag("--forest-audio-check") ||
        HasFlag("--forest-audio-preview") || HasFlag("--interface-check") || HasFlag("--interface-title-test");
#elif UNITY_WEBGL && !UNITY_EDITOR
    void OnApplicationFocus(bool focused){
        if(focused)return;
        forest?.SaveSandboxNow();
        PlayerPrefs.Save();
    }
#endif
    void OnApplicationQuit(){PlayerPrefs.Save();}
    void OnDestroy(){if(Instance!=this)return;SceneManager.sceneLoaded-=Loaded;DongbaLanguage.Changed-=RefreshLanguage;Time.timeScale=1;AudioListener.pause=false;Instance=null;}
}
}
