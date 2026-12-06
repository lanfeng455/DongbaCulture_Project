using System;
using UnityEngine;
namespace DongbaPrototype {
[CreateAssetMenu(menuName="Dongba/Chapter access settings",fileName="DongbaChapterSettings")]
public sealed class DongbaChapterSettings:ScriptableObject {
    [Tooltip("Exhibition only: show all implemented safe chapter entrances. Does not unlock a fifth mountain or write normal story progress.")]
    public bool exhibitionAllChapters;
    static DongbaChapterSettings settings;
    public static bool Exhibition=>Array.IndexOf(Environment.GetCommandLineArgs(),"--exhibit-chapters")>=0||(settings!=null?settings:settings=Resources.Load<DongbaChapterSettings>("DongbaChapterSettings"))?.exhibitionAllChapters==true;
}
}
