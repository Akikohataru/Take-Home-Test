using System;

namespace BlockOut.Data
{
    /// <summary>An exit cell and the only species it accepts.</summary>
    [Serializable]
    public class ExitData
    {
        public AnimalSpecies acceptedSpecies;
        public GridPosition gridPosition;

        public ExitData() { }

        public ExitData(AnimalSpecies acceptedSpecies, GridPosition gridPosition)
        {
            this.acceptedSpecies = acceptedSpecies;
            this.gridPosition = gridPosition;
        }

        public bool Accepts(AnimalSpecies species) => species == acceptedSpecies;
    }
}
