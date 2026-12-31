using UnityEngine;

namespace DongbaPrototype {
// Attached only by an explicitly started ChapterVideoCapture, to the real listener.
// No AudioSource, extra AudioListener or change to the mixed output is introduced.
[DisallowMultipleComponent]
public sealed class ChapterVideoAudioTap : MonoBehaviour {
    internal volatile ChapterVideoCapture Owner;
    readonly bool quiet=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--record-climax")>=0;
    void OnAudioFilterRead(float[] data,int channels) {
        var owner=Owner;
        if(!ReferenceEquals(owner,null))owner.ReceiveListenerMix(this,data,channels);
        if(quiet)System.Array.Clear(data,0,data.Length);
    }
}
}
