using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockOut.Data
{
    /// <summary>How one species looks on the board.</summary>
    [Serializable]
    public class SpeciesVisual
    {
        public AnimalSpecies species;
        [Tooltip("Prefab with an AnimalPiece component of this species.")]
        public GameObject prefab;
        [Tooltip("Colour of this species' exit gate.")]
        public Material exitMaterial;
        [Tooltip("Extra height above the board surface so the feet touch the cells.")]
        public float heightOffset;
    }

    /// <summary>
    /// The level list and the look of the board. Adding a level = adding a LevelData asset
    /// to <see cref="levels"/>; no code or scene changes.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Block Out/Game Config", order = 1)]
    public class GameConfig : ScriptableObject
    {
        [Header("Levels, in play order")]
        public List<LevelData> levels = new List<LevelData>();

        [Header("Species")]
        public List<SpeciesVisual> species = new List<SpeciesVisual>();

        [Header("Board")]
        public GameObject exitPrefab;
        public GameObject obstaclePrefab;
        public Material boardBaseMaterial;
        public Material cellLightMaterial;
        public Material cellDarkMaterial;

        public SpeciesVisual GetSpecies(AnimalSpecies value)
        {
            foreach (var s in species)
                if (s != null && s.species == value) return s;
            return null;
        }
    }
}
