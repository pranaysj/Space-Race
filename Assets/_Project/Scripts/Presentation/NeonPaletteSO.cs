using UnityEngine;
using SpaceRace.Core;

namespace SpaceRace.Presentation
{
    [CreateAssetMenu(fileName = "NeonPalette", menuName = "SpaceRace/Neon Palette")]
    public sealed class NeonPaletteSO : ScriptableObject
    {
        [SerializeField] private NeonPaletteData data = NeonPaletteData.CreateDefault();

        public NeonPaletteData Data => data;

        private void Reset()
        {
            data = NeonPaletteData.CreateDefault();
        }
    }
}

