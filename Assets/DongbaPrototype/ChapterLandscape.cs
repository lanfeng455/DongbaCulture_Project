using UnityEngine;

namespace DongbaPrototype {
// References to the same single sprites used by the puzzles, including in a
// cold start from Title when none of the destination scene is resident.
public sealed class ChapterLandscape : ScriptableObject {
    public Sprite hill, pine, snake, fox, bear, boar, chestnut, bird;
}
}
