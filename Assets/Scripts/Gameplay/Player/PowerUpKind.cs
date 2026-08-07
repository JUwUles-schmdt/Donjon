namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Ce qu'on trouve dans un coffre.
    ///
    /// Trois passifs et trois actifs, et la différence entre les deux est ce qui fait le fond du
    /// niveau. Un passif se ramasse et s'oublie : il rend plus fort pour tout le reste de la
    /// descente, sans rien demander. Un actif se garde en main, se déclenche et revient quelques
    /// secondes plus tard — le trouver ne vaut rien, c'est savoir à quel moment l'employer, et
    /// lequel des six on veut avoir sous la main, qui vaut quelque chose.
    ///
    /// Rien de tout cela ne survit au niveau. Ce sont des trouvailles, pas des achats : l'armurerie
    /// et le shop restent le seul endroit où l'on progresse d'une partie à l'autre.
    /// </summary>
    public enum PowerUpKind
    {
        /// <summary>Passif : des points de vie maximum en plus, rendus sur-le-champ.</summary>
        Vigueur = 0,

        /// <summary>Passif : on marche plus vite, ce qui compte dans un dédale.</summary>
        Celerite = 1,

        /// <summary>Passif : chaque coup porte plus fort.</summary>
        Tranchoir = 2,

        /// <summary>Actif, réutilisable : rend une bonne part des points de vie perdus.</summary>
        Panacee = 3,

        /// <summary>Actif, réutilisable : repousse et blesse tout ce qui est autour, d'un coup.</summary>
        Souffle = 4,

        /// <summary>Actif, réutilisable : une ruée qui traverse un couloir entier.</summary>
        Elan = 5
    }
}
