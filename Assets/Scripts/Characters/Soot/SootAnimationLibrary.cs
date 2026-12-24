using System;
using UnityEngine;

namespace RogueLike25D
{
    [Serializable]
    public sealed class SootDirectionParts
    {
        public string direction;
        public Sprite[] parts;
        public Material material;
        public Vector2 leftPalm, rightPalm; // Sprite-local palm centres, calibrated from each arm silhouette.
    }

    [CreateAssetMenu(menuName = "RogueLike25D/Soot animation library")]
    public sealed class SootAnimationLibrary : ScriptableObject
    {
        // Down, DownRight, Right, UpRight, Up. Left facings mirror the right facings.
        public SootDirectionParts[] directions;
        public bool IsReady => directions != null && directions.Length == 5;
    }
}
