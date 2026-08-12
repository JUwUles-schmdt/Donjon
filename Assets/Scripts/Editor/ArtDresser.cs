using System.IO;
using Donjon.Core.Art;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Habille une primitive du modèle prévu pour son rôle, quand il y en a un.
    ///
    /// <b>Un seul point d'entrée dans tout le montage</b> : <see cref="MaterialBuilder.Paint"/>.
    /// Tout ce qui se voit passe déjà par là pour recevoir sa couleur, avec le nom de son rôle en
    /// main ; brancher l'habillage ailleurs aurait voulu dire retrouver et modifier deux cent
    /// cinquante endroits, et en oublier. Ici, ajouter un modèle à un rôle suffit à l'habiller
    /// partout où ce rôle est peint — les dix-huit murs d'une salle d'un coup.
    ///
    /// Ce qui est remplacé est <b>la forme, jamais le corps</b>. La primitive garde son
    /// collisionneur, sa taille, ses composants et sa place ; elle perd son maillage et son rendu,
    /// et reçoit le modèle en enfant. C'est la seule règle qui permette d'habiller un jeu déjà
    /// équilibré : la portée d'une morsure, la hauteur d'un bastingage et la largeur d'un couloir ne
    /// bougent pas d'un pouce, et retirer le modèle rend exactement le jeu d'avant.
    ///
    /// Deux façons de désigner un modèle, dans cet ordre :
    /// <list type="number">
    /// <item>le catalogue d'art, qui porte aussi les corrections d'échelle et d'orientation ;</item>
    /// <item>la convention de nom : un fichier <c>Assets/Art/Models/&lt;Rôle&gt;</c>, quelle qu'en
    /// soit l'extension usuelle, posé à plat ou dans un sous-dossier. Rien à régler, rien à cliquer
    /// — importer un pack et renommer le modèle qu'on garde suffit.</item>
    /// </list>
    /// </summary>
    public static class ArtDresser
    {
        /// <summary>Le catalogue, seul asset que le montage renseigne sans jamais l'écraser.</summary>
        public const string CatalogPath = CatalogBuilder.SettingsFolder + "/ArtCatalog.asset";

        /// <summary>Où poser un modèle pour qu'il soit pris sans rien régler : un fichier par rôle.</summary>
        public const string ModelsFolder = "Assets/Art/Models";

        /// <summary>
        /// Le nom de l'enfant qui porte le modèle. Fixe, et pris à l'exécution plutôt que redit
        /// ici : c'est à ce nom que la teinte reconnaît la peau d'un objet habillé.
        /// </summary>
        public const string ModelChildName = TintGroup.ModelChildName;

        /// <summary>
        /// Les extensions cherchées sous <see cref="ModelsFolder"/>, dans l'ordre. Un prefab
        /// d'abord : c'est la seule forme où l'on peut avoir corrigé quelque chose soi-même.
        /// </summary>
        private static readonly string[] s_extensions = { ".prefab", ".fbx", ".obj", ".blend", ".glb", ".gltf" };

        /// <summary>
        /// Pose le modèle du rôle sur cet objet, s'il en existe un. Rend faux quand rien n'est
        /// prévu — ce qui est le cas ordinaire, et laisse la primitive telle quelle.
        /// </summary>
        public static bool Dress(GameObject target, string role)
        {
            if (target == null || string.IsNullOrEmpty(role))
            {
                return false;
            }

            ArtEntry entry = FindEntry(role);
            GameObject model = entry != null && entry.Model != null ? entry.Model : FindByConvention(role);

            if (model == null)
            {
                return false;
            }

            return Dress(target, model, entry);
        }

        /// <summary>
        /// Pose un modèle donné, sans passer par le catalogue. Sépare ce qui se décide — quel modèle
        /// pour quel rôle — de ce qui se fait, et rend le second exerçable seul.
        /// </summary>
        public static bool Dress(GameObject target, GameObject model, ArtEntry entry)
        {
            if (target == null || model == null)
            {
                return false;
            }

            Undress(target);

            if (!TryMeasureTarget(target, out Vector3 targetSize, out Vector3 targetCenter))
            {
                // Sans maillage, on ne sait pas quelle place le modèle doit prendre. Un point
                // d'ancrage ou un volume de détection n'a d'ailleurs rien à montrer.
                return false;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;

            if (instance == null)
            {
                instance = Object.Instantiate(model);
            }

            instance.name = ModelChildName;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(Euler(entry)));
            Strip(instance, target.layer);
            ImportedMaterialConverter.Convert(instance);

            if (!TryWorldBounds(instance, out Bounds modelBounds))
            {
                Debug.LogWarning($"{nameof(ArtDresser)} : le modèle {model.name} n'a rien à afficher, {target.name} garde sa primitive.");
                Object.DestroyImmediate(instance);
                return false;
            }

            float factor = Factor(entry, targetSize, modelBounds.size);
            Vector3 natural = instance.transform.localScale;
            Vector3 lossy = target.transform.lossyScale;

            instance.transform.SetParent(target.transform, false);
            instance.transform.localRotation = Quaternion.Euler(Euler(entry));
            instance.transform.localPosition = Vector3.zero;

            // L'échelle du parent est annulée avant d'appliquer la sienne : une primitive aplatie —
            // le rat l'est d'un tiers en hauteur — écraserait sinon le modèle dans les mêmes
            // proportions, et l'on aurait un beau modèle passé au rouleau.
            instance.transform.localScale = new Vector3(
                natural.x * factor / Safe(lossy.x),
                natural.y * factor / Safe(lossy.y),
                natural.z * factor / Safe(lossy.z));

            Center(instance, targetCenter);
            instance.transform.localPosition += Offset(entry);

            Undecorate(target);
            return true;
        }

        /// <summary>
        /// Retire l'habillage déjà posé. Appelé avant d'en poser un : un montage se rejoue autant de
        /// fois qu'on veut, et deux modèles l'un dans l'autre ne se verraient que de très près.
        /// </summary>
        public static void Undress(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            Transform existing = target.transform.Find(ModelChildName);

            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }
        }

        /// <summary>
        /// Le catalogue, relu à chaque appel plutôt que gardé.
        ///
        /// Le montage ouvre six scènes à la suite, et ouvrir une scène décharge les assets que plus
        /// rien ne retient : un catalogue transporté d'une scène à l'autre deviendrait une référence
        /// morte, qui se comporte comme <c>null</c> sans le dire. C'est le même piège que les
        /// catalogues de niveaux, et il coûte ici une relecture par objet peint — le prix de ne
        /// jamais habiller la moitié d'un niveau.
        /// </summary>
        private static ArtEntry FindEntry(string role)
        {
            ArtCatalog catalog = AssetDatabase.LoadAssetAtPath<ArtCatalog>(CatalogPath);

            if (catalog == null)
            {
                return null;
            }

            return catalog.TryGet(role, out ArtEntry entry) ? entry : null;
        }

        /// <summary>
        /// Cherche <c>Assets/Art/Models/&lt;Rôle&gt;</c>, une extension après l'autre. Par chemin
        /// direct et non par recherche dans la base : cette question se pose une fois par objet
        /// peint, et une recherche coûterait cent fois plus qu'une lecture qui échoue.
        /// </summary>
        private static GameObject FindByConvention(string role)
        {
            foreach (string extension in s_extensions)
            {
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsFolder}/{role}{extension}");

                if (model != null)
                {
                    return model;
                }
            }

            return FindInPackFolder(role);
        }

        /// <summary>
        /// Le même rôle, cherché cette fois dans les sous-dossiers.
        ///
        /// <b>Pourquoi les sous-dossiers existent</b> : les kits libres livrent presque tous leur
        /// texture sous le même nom — cinq des kits retenus embarquent un <c>colormap.png</c> —, et
        /// un modèle importé désigne la sienne par un chemin relatif à sa propre place. Tout mettre
        /// à plat ferait donc résoudre les cinq vers la même image, et l'on aurait un navire peint
        /// aux couleurs d'un donjon, sans qu'aucune erreur ne le dise. Un dossier par kit, avec son
        /// atlas à côté, rend cette résolution juste — et le nom du fichier reste le rôle.
        ///
        /// Un seul parcours du dossier plutôt qu'une lecture par extension, et rien n'est gardé
        /// d'un appel à l'autre : ce qu'on garderait serait un chemin, mais un <c>GameObject</c>
        /// retenu par-dessus l'ouverture d'une scène deviendrait une référence morte.
        /// </summary>
        private static GameObject FindInPackFolder(string role)
        {
            if (!Directory.Exists(ModelsFolder))
            {
                return null;
            }

            string best = null;
            int bestRank = int.MaxValue;

            foreach (string path in Directory.EnumerateFiles(ModelsFolder, $"{role}.*", SearchOption.AllDirectories))
            {
                // La casse compte : c'est le nom du rôle, et Windows ne la distinguerait pas seul.
                // Écarte aussi les « <Rôle>.fbx.meta », que le motif attrape sans cela.
                if (!string.Equals(Path.GetFileNameWithoutExtension(path), role, System.StringComparison.Ordinal))
                {
                    continue;
                }

                int rank = Rank(Path.GetExtension(path));

                if (rank < bestRank)
                {
                    bestRank = rank;
                    best = path;
                }
            }

            return best == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(best.Replace('\\', '/'));
        }

        /// <summary>Le rang de l'extension dans l'ordre de préférence ; hors liste, jamais retenu.</summary>
        private static int Rank(string extension)
        {
            for (int i = 0; i < s_extensions.Length; i++)
            {
                if (string.Equals(s_extensions[i], extension, System.StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            return int.MaxValue;
        }

        /// <summary>
        /// La place que le modèle doit prendre : celle du maillage de la primitive, mise à son
        /// échelle. Prise sur le maillage et non sur le rendu, dont la boîte est celle du monde et
        /// enfle dès que l'objet est tourné.
        /// </summary>
        private static bool TryMeasureTarget(GameObject target, out Vector3 size, out Vector3 center)
        {
            size = Vector3.zero;
            center = Vector3.zero;

            MeshFilter filter = target.GetComponent<MeshFilter>();

            if (filter == null || filter.sharedMesh == null)
            {
                return false;
            }

            Bounds local = filter.sharedMesh.bounds;
            Vector3 lossy = target.transform.lossyScale;

            size = new Vector3(
                Mathf.Abs(local.size.x * lossy.x),
                Mathf.Abs(local.size.y * lossy.y),
                Mathf.Abs(local.size.z * lossy.z));
            center = target.transform.TransformPoint(local.center);
            return true;
        }

        /// <summary>La boîte qui contient tout ce que le modèle affiche, maillages animés compris.</summary>
        private static bool TryWorldBounds(GameObject instance, out Bounds bounds)
        {
            bounds = default;
            bool any = false;

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                if (renderer is ParticleSystemRenderer)
                {
                    // Un système de particules n'a pas de taille au repos : le compter donnerait une
                    // boîte tantôt vide, tantôt immense, et un modèle qui change de taille à chaque
                    // montage.
                    continue;
                }

                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                    continue;
                }

                bounds.Encapsulate(renderer.bounds);
            }

            return any && bounds.size.sqrMagnitude > 0f;
        }

        /// <summary>
        /// De combien grossir le modèle. Le plus petit des trois rapports : le modèle tient dans le
        /// volume de la primitive au lieu d'en déborder, et garde ses proportions — un rat étiré
        /// pour remplir une capsule aplatie serait pire que la capsule.
        /// </summary>
        private static float Factor(ArtEntry entry, Vector3 targetSize, Vector3 modelSize)
        {
            float scale = entry != null ? entry.Scale : 1f;

            if (entry != null && !entry.FitToShape)
            {
                return scale;
            }

            float fit = Mathf.Min(
                Ratio(targetSize.x, modelSize.x),
                Ratio(targetSize.y, modelSize.y),
                Ratio(targetSize.z, modelSize.z));

            return (fit > 0f ? fit : 1f) * scale;
        }

        /// <summary>Un axe que le modèle n'occupe pas — une pancarte plate — ne contraint rien.</summary>
        private static float Ratio(float target, float model)
        {
            return model > 0.0001f ? target / model : float.MaxValue;
        }

        /// <summary>
        /// Recentre le modèle sur la primitive. Sans cela, un modèle dont le pivot est aux pieds —
        /// c'est-à-dire à peu près tous — s'enfonce de la moitié de sa hauteur dans le sol, et l'on
        /// croit à un défaut de terrain.
        /// </summary>
        private static void Center(GameObject instance, Vector3 targetCenter)
        {
            if (TryWorldBounds(instance, out Bounds placed))
            {
                instance.transform.position += targetCenter - placed.center;
            }
        }

        /// <summary>
        /// Ce qu'un modèle importé apporte et dont le jeu ne veut pas : des collisionneurs, qui
        /// doubleraient ceux de la primitive et feraient rebondir le joueur sur une deuxième forme
        /// invisible, et des corps physiques, qui le feraient tomber tout seul.
        /// </summary>
        private static void Strip(GameObject instance, int layer)
        {
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.DestroyImmediate(collider);
            }

            foreach (Rigidbody body in instance.GetComponentsInChildren<Rigidbody>(true))
            {
                Object.DestroyImmediate(body);
            }

            foreach (Transform child in instance.GetComponentsInChildren<Transform>(true))
            {
                child.gameObject.layer = layer;
            }
        }

        /// <summary>
        /// Éteint la forme de la primitive, sans rien retirer.
        ///
        /// Éteinte et non détruite, pour deux raisons. Le montage garde des références sur ces
        /// rendus une fois la peinture faite — le couvercle d'un coffre en est une —, et les
        /// détruire les remplacerait par « None » en silence, ce que le dépôt a déjà payé une fois.
        /// Et un maillage qui sert aussi de collisionneur, comme celui d'un sol en plan, ouvrirait
        /// un trou par où tout le monde tombe.
        ///
        /// Ce qui teinte à l'exécution ne s'y trompe pas : <see cref="Donjon.Core.Art.TintGroup"/>
        /// ne retient que ce qui s'affiche vraiment.
        /// </summary>
        private static void Undecorate(GameObject target)
        {
            Renderer renderer = target.GetComponent<Renderer>();

            if (renderer != null)
            {
                renderer.enabled = false;
            }
        }

        private static Vector3 Euler(ArtEntry entry) => entry != null ? entry.Euler : Vector3.zero;

        private static Vector3 Offset(ArtEntry entry) => entry != null ? entry.Offset : Vector3.zero;

        private static float Safe(float scale) => Mathf.Abs(scale) > 0.0001f ? scale : 1f;
    }
}
