namespace Donjon.Editor
{
    /// <summary>
    /// Les points d'intérêt de l'interface du hub auxquels la scène doit se raccorder. Le shop,
    /// l'armurerie et le tableau de quêtes se montent de la même façon : c'est ce qui permet au
    /// constructeur de scène de les poser tous les trois avec un seul bout de code.
    /// </summary>
    public readonly struct HubUi
    {
        public HubUi(HubStation shop, HubStation armory, HubStation questBoard)
        {
            Shop = shop;
            Armory = armory;
            QuestBoard = questBoard;
        }

        /// <summary>Le comptoir des améliorations.</summary>
        public HubStation Shop { get; }

        /// <summary>Le râtelier où chacun choisit l'arme qu'il porte.</summary>
        public HubStation Armory { get; }

        /// <summary>Le tableau où sont affichées les trois propositions de niveau.</summary>
        public HubStation QuestBoard { get; }
    }
}
