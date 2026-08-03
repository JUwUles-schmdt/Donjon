namespace Donjon.Core.Combat
{
    /// <summary>
    /// Le seul contrat que l'arme d'un joueur connaît. C'est ce qui permet à chaque niveau
    /// d'apporter ses propres ennemis sans que le combat ait à les connaître : une caisse à
    /// nettoyer, une pièce d'échecs et un alien l'implémentent de la même façon.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        void TakeDamage(DamageInfo damage);
    }
}
