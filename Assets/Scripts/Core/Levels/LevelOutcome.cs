namespace Donjon.Core.Levels
{
    /// <summary>
    /// L'issue d'un niveau. C'est tout ce qu'un niveau a besoin de dire à la boucle :
    /// il ne connaît ni l'argent, ni le barème, ni le hub.
    /// </summary>
    public enum LevelOutcome
    {
        Reussite = 0,
        Echec = 1
    }
}
