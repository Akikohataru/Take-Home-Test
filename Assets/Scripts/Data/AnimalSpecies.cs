namespace BlockOut.Data
{
    /// <summary>
    /// Species an animal can have. Exits accept exactly one species.
    /// Append new values at the end: existing level assets store these as integers.
    /// </summary>
    public enum AnimalSpecies
    {
        Cat = 0,
        Dog = 1,
        Rabbit = 2,
        Bear = 3,
    }
}
