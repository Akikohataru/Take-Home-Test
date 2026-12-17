using System;

namespace BlockOut.Data
{
    /// <summary>Which animal starts on which cell of a level.</summary>
    [Serializable]
    public class AnimalSpawnData
    {
        public AnimalSpecies species;
        public GridPosition gridPosition;

        public AnimalSpawnData() { }

        public AnimalSpawnData(AnimalSpecies species, GridPosition gridPosition)
        {
            this.species = species;
            this.gridPosition = gridPosition;
        }
    }
}
