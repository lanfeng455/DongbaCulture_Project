#if UNITY_WEBGL && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Runtime.InteropServices;

namespace DongbaPrototype {
public partial class ObliqueForest {
    internal int TouchLayout => NatureEditorOpen||NatureWelcomeVisible?4:
        InScrollWorld||HomewardPaperVisible?3:NeedsOpeningAxe||RestorationOfferingActive||ForestCareAvailable&&!ForestDamageAvailable?5:ForestDamageAvailable&&!ForestCareAvailable?6:1;
}
public sealed partial class DongbaInterface {
    [DllImport("__Internal")] static extern int ForestReadTouch(int layout,int chinese);
    static readonly Key[] TouchKeys={Key.W,Key.A,Key.S,Key.D,Key.Space,Key.J,Key.E,Key.M,Key.F8,Key.Enter,Key.B,Key.Tab};
    static Keyboard touchKeyboard;
    static int previousMask;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InstallTouch(){
        InputSystem.onBeforeUpdate-=ReadTouch;
        InputSystem.onBeforeUpdate+=ReadTouch;
        previousMask=0;
    }
    static void ReadTouch(){
        if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;
        var ui=Instance;
        int layout=1;
        if(ui==null||ui.onTitle||ui.loading)layout=0;
        else if(GameplayBlocked)layout=7;
        else if(RescueFatherCutscene.Guiding!=null)layout=8; // Touch the lamps directly, without movement controls.
        else if(DialogueAdvanceInput.DialogueActive)layout=2;
        else if(ui.forest!=null&&ui.forest.isActiveAndEnabled&&
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="ObliqueForest")
            layout=ui.forest.TouchLayout;
        int mask=ForestReadTouch(layout,DongbaLanguage.Chinese?1:0);
        if(mask==previousMask)return;
        previousMask=mask;
        if(touchKeyboard==null||!touchKeyboard.added)touchKeyboard=InputSystem.AddDevice<Keyboard>();
        var state=new KeyboardState();
        for(int i=0;i<TouchKeys.Length;i++)if((mask&(1<<i))!=0)state.Set(TouchKeys[i],true);
        touchKeyboard.MakeCurrent();
        InputSystem.QueueStateEvent(touchKeyboard,state);
    }
}
}
#endif
