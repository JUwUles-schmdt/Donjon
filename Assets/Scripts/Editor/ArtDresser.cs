using System.IO;
using Donjon.Core.Art;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Habille une primitive du modèle prévu pour son rôle, quand le catalogue le demande.
    ///
    /// <b>Un seul point d'entrée dans tout le montage</b> : <see cref="MaterialBuilder.Paint"/>.
    /// Tout ce qui se voit passe déjà par là pour recevoir sa couleur, avec le nom de son rôle en
    /// main ; brancher l'habillage ailleurs aurait voulu dire retrouver et modifier deux cent
    /// cinquante endroits, et en oublier.
    ///
    /// Ce qui est remplacé est <b>la forme, jamais le corps</b>. La primitive garde son
    /// collisionneur, sa taille, ses composants et sa place ; elle perd son maillage et son rendu,
    /// et reçoit le modèle en enfant. C'est la seule règle qui permette d'habiller un jeu déjà
    /// équilibré : la portée d'une morsure, la hauteur d'un bastingage et la largeur d'un couloir ne
    /// bougent pas d'un pouce, et retirer le modèle rend exactement le jeu d'avant.
    ///
    /// <b>Rien ne s'habille qui n'ait été demandé, rôle par rôle.</b> Le catalogue d'art décide seul,
    /// par le mode d'ajustement de la ligne — voir <see cref="ArtFit"/>, qui dit aussi pourquoi. Un
    /// modèle déposé sous <see cref="ModelsFolder"/> ne fait rien tant que son rôle est éteint : la
    /// convention de nom sert à trouver le fichier, jamais à décider qu'on le porte. C'est ce qui
    /// permet d'habiller le jeu un lot à la fois, de le regarder tourner, et de passer au suivant.
    /// </summary>
    public static class ArtDresser
    {
        /// <summary>Le catalogue, seul asset que le montage renseigne sans jamais l'écraser.</summary>
        public const string CatalogPath = CatalogBuilder.SettingsFolder + "/ArtCatalog.asset";

        /// <summary>Où poser un modèle pour qu'il soit trouvé sans rien régler : un fichier par rôle.</summary>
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

        /// <summary>En deçà, une dimension est tenue pour nulle : un plan n'a pas d'épaisseur.</summary>
        private const float Epsilon = 0.0001f;

        /// <summary>
        /// Pose le modèle du rôle sur cette primitive, si le catalogue le demande. Rend faux quand
        /// le rôle est éteint, ce qui est le cas ordinaire, et laisse la primitive telle quelle.
        /// </summary>
        public static bool Dress(GameObject target, string role)
        {
            if (target == null || !TryResolve(role, out ArtEntry entry, out GameObject model))
            {
                return false;
            }

            return Dress(target, model, entry);
        }

        /// <summary>
        /// Pose un modèle donné sur une primitive, sans passer par le catalogue pour le choisir.
        /// Sépare ce qui se décide — quel modèle pour quel rôle — de ce qui se fait, et rend le
        /// second exerçable seul.
        /// </summary>
        public static bool Dress(GameObject target, GameObject model, ArtEntry entry)
        {
            if (target == null || model == null || entry == null || !entry.IsDressed)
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

            if (!Place(target, model, entry, targetSize, targetCenter))
            {
                return false;
            }

            Undecorate(target);
            return true;
        }

        /// <summary>
        /// Habille un assemblage : un objet sans forme à lui, dont tout ce qui se voit est porté par
        /// ses enfants. C'est le cas des armes, faites de quatre à huit primitives sous une racine
        /// qui n'en est pas une.
        ///
        /// Il fallait un second chemin parce que le premier mesure le maillage de la primitive, et
        /// qu'ici il n'y en a pas. Le reste est identique, y compris la règle : les morceaux sont
        /// éteints et non détruits, si bien que retirer le modèle rend l'arme d'avant, et que la
        /// sphère de détection qui porte les coups n'apprend jamais que quelque chose a changé.
        /// </summary>
        public static bool DressAssembly(GameObject root, string role)
        {
            if (root == null || !TryResolve(role, out ArtEntry entry, out GameObject model))
            {
                return false;
            }

            Undress(root);

            // Mesuré dans le repère de la racine, et non dans celui du monde : une arme est tenue
            // inclinée, et sa boîte alignée sur le monde serait bien plus grande que la lame — on
            // habillerait une épée d'un modèle taillé pour sa diagonale.
            if (!TryMeasure(root, root.transform, out Bounds assembled))
            {
                return false;
            }

            if (!Place(root, model, entry, assembled.size, root.transform.TransformPoint(assembled.center)))
            {
                return false;
            }

            // Tout ce qui se voyait s'éteint, sauf le modèle qu'on vient de poser. Éteint et non
            // détruit, pour la même raison qu'une primitive habillée : les morceaux portent le
            // matériau de leur rôle, et ce sont eux que la teinte retrouve si le modèle s'en va.
            Transform posed = root.transform.Find(ModelChildName);

            foreach (Renderer part in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!part.transform.IsChildOf(posed))
                {
                    part.enabled = false;
                }
            }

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
        /// Ce que le catalogue dit d'un rôle : sa ligne et son modèle, ou rien.
        ///
        /// <b>La garde de tout l'habillage tient dans ce <c>IsDressed</c>.</b> Un rôle qu'aucune
        /// ligne ne déclare habillé s'arrête ici, avant même qu'on cherche un fichier — et un pack
        /// entier déposé sous <see cref="ModelsFolder"/> reste sans effet jusqu'à ce qu'on l'ait
        /// voulu ligne par ligne.
        /// </summary>
        private static bool TryResolve(string role, out ArtEntry entry, out GameObject model)
        {
            entry = null;
            model = null;

            if (string.IsNullOrEmpty(role))
            {
                return false;
            }

            entry = FindEntry(role);

            if (entry == null || !entry.IsDressed)
            {
                return false;
            }

            model = entry.Model != null ? entry.Model : FindByConvention(role);
            return model != null;
        }

        /// <summary>
        /// Instancie le modèle, le met à la taille voulue et le pose au centre de ce qu'il habille.
        /// Le seul endroit où un modèle prend sa place, que ce qu'il remplace soit une primitive ou
        /// un assemblage.
        /// </summary>
        private static bool Place(
            GameObject target,
            GameObject model,
            ArtEntry entry,
            Vector3 targetSize,
            Vector3 targetCenter)
        {
            GameObject instance = PrefabUtility.InstantiatePrefab(model) as GameObject;

            if (instance == null)
            {
                instance = Object.Instantiate(model);
            }

            instance.name = ModelChildName;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(entry.Euler));
            Strip(instance, target.layer);
            ImportedMaterialConverter.Convert(instance);

            // Mesuré après la correction d'orientation, et c'est voulu : un modèle couché qu'on
            // redresse n'a plus la même hauteur, et c'est la hauteur d'après qu'on veut ajuster.
            if (!TryMeasure(instance, null, out Bounds modelBounds))
            {
                Debug.LogWarning($"{nameof(ArtDresser)} : le modèle {model.name} n'a rien à afficher, {target.name} garde sa primitive.");
                Object.DestroyImmediate(instance);
                return false;
            }

            float factor = Factor(entry, targetSize, modelBounds.size);

            if (!Plausible(factor, modelBounds.size, targetSize))
            {
                Debug.LogError(
                    $"{nameof(ArtDresser)} : le modèle {model.name} sortirait à "
                    + $"{(modelBounds.size * factor).ToString("F3")} pour une primitive de "
                    + $"{targetSize.ToString("F3")} — mesure douteuse, {target.name} garde sa primitive. "
                    + $"Corrige le mode ou l'échelle de son rôle dans {CatalogPath}.");
                Object.DestroyImmediate(instance);
                return false;
            }

            Vector3 natural = instance.transform.localScale;
            Vector3 lossy = target.transform.lossyScale;

            instance.transform.SetParent(target.transform, false);
            instance.transform.localRotation = Quaternion.Euler(entry.Euler);
            instance.transform.localPosition = Vector3.zero;

            // L'échelle du parent est annulée avant d'appliquer la sienne : une primitive aplatie —
            // le rat l'est d'un tiers en hauteur — écraserait sinon le modèle dans les mêmes
            // proportions, et l'on aurait un beau modèle passé au rouleau.
            instance.transform.localScale = new Vector3(
                natural.x * factor / Safe(lossy.x),
                natural.y * factor / Safe(lossy.y),
                natural.z * factor / Safe(lossy.z));

            Align(instance, entry.Fit, targetCenter, targetSize);
            instance.transform.localPosition += entry.Offset;
            return true;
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
        ///
        /// Trouver n'est pas porter : on n'arrive ici que pour un rôle que le catalogue a déjà
        /// déclaré habillé.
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

        /// <summary>
        /// La boîte qui contient tout ce qu'un objet affiche, exprimée dans le repère demandé —
        /// celui du monde quand <paramref name="space"/> est nul, sinon celui d'une racine.
        ///
        /// <b>Deux relevés selon la nature du rendu, et il a fallu se tromper deux fois pour trouver
        /// lesquels.</b>
        ///
        /// Un maillage ordinaire se mesure sur son maillage, dans le repère de son objet : c'est
        /// exact, et c'est ce qui permet de mesurer une épée inclinée comme une épée plutôt que
        /// comme sa diagonale.
        ///
        /// Une peau se mesure sur sa boîte du monde, et sur rien d'autre. Ses sommets vivent dans
        /// l'espace de liaison du squelette, ses os portent l'échelle, et sa boîte locale n'est
        /// exprimée dans aucun des deux : composer l'un de ces relevés à la main revient à
        /// appliquer deux fois une échelle qu'on ne voit pas. Le rat en est sorti deux cent
        /// cinquante fois trop petit, c'est-à-dire invisible. <c>Renderer.bounds</c> est du monde
        /// sans ambiguïté, et c'est le moteur qui l'a composée.
        ///
        /// Un système de particules n'apparaît dans ni l'un ni l'autre : le compter donnerait une
        /// boîte tantôt vide, tantôt immense, et un modèle qui change de taille à chaque montage.
        /// </summary>
        private static bool TryMeasure(GameObject root, Transform space, out Bounds bounds)
        {
            bounds = default;
            bool any = false;

            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null && filter.GetComponent<MeshRenderer>() != null)
                {
                    Accumulate(filter.transform, filter.sharedMesh.bounds, space, ref bounds, ref any);
                }
            }

            foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skinned.sharedMesh != null)
                {
                    // Une peau se mesure sur sa boîte du monde, et sur rien d'autre.
                    //
                    // Ni son maillage ni sa boîte locale ne vivent dans le repère de son rendu : les
                    // sommets d'une peau sont exprimés dans l'espace de liaison du squelette, et les
                    // os portent l'échelle. Les composer à la main, c'est appliquer deux fois une
                    // échelle qu'on ne voit pas — le rat en est sorti deux cent cinquante fois trop
                    // petit, c'est-à-dire invisible. <c>Renderer.bounds</c> est du monde, sans
                    // ambiguïté, et c'est le moteur qui l'a composée.
                    Accumulate(null, skinned.bounds, space, ref bounds, ref any);
                }
            }

            return any && bounds.size.sqrMagnitude > 0f;
        }

        /// <summary>
        /// Ajoute les huit sommets d'une boîte, ramenés dans le repère voulu.
        ///
        /// <paramref name="frame"/> est le repère où la boîte est exprimée, ou <c>null</c> quand
        /// elle est déjà celle du monde. <paramref name="space"/> est celui où l'on veut le
        /// résultat, ou <c>null</c> pour le monde.
        /// </summary>
        private static void Accumulate(Transform frame, Bounds box, Transform space, ref Bounds bounds, ref bool any)
        {
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 point = box.center + Vector3.Scale(
                    box.extents,
                    new Vector3(
                        (corner & 1) == 0 ? -1f : 1f,
                        (corner & 2) == 0 ? -1f : 1f,
                        (corner & 4) == 0 ? -1f : 1f));

                if (frame != null)
                {
                    point = frame.TransformPoint(point);
                }

                if (space != null)
                {
                    point = space.InverseTransformPoint(point);
                }

                if (!any)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    any = true;
                    continue;
                }

                bounds.Encapsulate(point);
            }
        }

        /// <summary>
        /// De combien grossir le modèle, d'après ce que le rôle demande. Voir <see cref="ArtFit"/> :
        /// c'est là que chaque mode est justifié, et pourquoi il n'y en a pas un bon pour tout.
        /// </summary>
        private static float Factor(ArtEntry entry, Vector3 targetSize, Vector3 modelSize)
        {
            float scale = entry.Scale;

            switch (entry.Fit)
            {
                case ArtFit.Hauteur:
                    return Usable(Ratio(targetSize.y, modelSize.y)) * scale;

                case ArtFit.Longueur:
                    return Usable(Ratio(Largest(targetSize), Largest(modelSize))) * scale;

                case ArtFit.Volume:
                    return Usable(Mathf.Min(
                        Ratio(targetSize.x, modelSize.x),
                        Ratio(targetSize.y, modelSize.y),
                        Ratio(targetSize.z, modelSize.z))) * scale;

                default:
                    // Taille — et Aucun, qui n'arrive jamais jusqu'ici.
                    return scale;
            }
        }

        /// <summary>
        /// Si la taille qui va sortir a un rapport crédible avec la primitive qu'elle habille.
        ///
        /// <b>Ce contrôle est la leçon d'un rat invisible.</b> Une mesure fausse ne se voit pas :
        /// elle rend un facteur, le facteur rend un modèle, et le modèle est posé — deux cent
        /// cinquante fois trop petit, avec la primitive éteinte par-dessus le marché. On perd alors
        /// une créature entière sans qu'aucune erreur soit signalée, et l'on cherche du côté du
        /// catalogue ou du fichier.
        ///
        /// La bande est large à dessein — d'un vingtième à cinq fois la primitive. Il ne s'agit pas
        /// de juger du goût : un modèle qui déborde un peu de son collisionneur est voulu, et
        /// l'échelle du rôle sert justement à cela. Il s'agit d'attraper ce qui n'a plus aucun
        /// rapport avec ce qu'on habille, c'est-à-dire une mesure qui s'est trompée d'ordre de
        /// grandeur. Dans ce cas la primitive reste, et le jeu reste jouable.
        /// </summary>
        private static bool Plausible(float factor, Vector3 modelSize, Vector3 targetSize)
        {
            float sorti = Largest(modelSize) * factor;
            float attendu = Largest(targetSize);

            if (sorti <= Epsilon || attendu <= Epsilon)
            {
                return false;
            }

            float rapport = sorti / attendu;
            return rapport > 0.05f && rapport < 5f;
        }

        /// <summary>Un axe que le modèle n'occupe pas — une pancarte plate — ne contraint rien.</summary>
        private static float Ratio(float target, float model)
        {
            return model > Epsilon ? target / model : float.MaxValue;
        }

        /// <summary>
        /// Un rapport dont on peut se servir. Un modèle sans épaisseur sur tous ses axes rendrait
        /// un rapport infini, et l'échelle infinie qui va avec : mieux vaut le poser tel quel et
        /// le voir de travers que faire disparaître la scène autour.
        /// </summary>
        private static float Usable(float ratio)
        {
            return ratio > 0f && ratio < float.MaxValue ? ratio : 1f;
        }

        /// <summary>La plus grande dimension d'une boîte : sa longueur, quel que soit l'axe qui la porte.</summary>
        private static float Largest(Vector3 size)
        {
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z));
        }

        /// <summary>
        /// Pose le modèle dans le volume de la primitive. Sans cela, un modèle dont le pivot est aux
        /// pieds — c'est-à-dire à peu près tous — s'enfonce de la moitié de sa hauteur dans le sol,
        /// et l'on croit à un défaut de terrain.
        ///
        /// <b>Ce qui tient au sol se pose par les pieds, jamais par le milieu de sa boîte.</b> Un
        /// modèle n'a presque jamais les proportions de la primitive qu'il habille : le rat est
        /// trois fois plus long que haut, sa capsule ne l'est pas, et deux boîtes de proportions
        /// différentes centrées l'une sur l'autre laissent le corps flotter d'autant. Aligner les
        /// bas fait tomber le modèle sur le plancher de la primitive, qui est exactement où
        /// s'arrête son collisionneur — donc sur le sol, quoi que mesure le modèle.
        ///
        /// Ce qui n'a pas de sol sous soi se centre : le requin qui nage et l'arme qu'on tient.
        /// </summary>
        private static void Align(GameObject instance, ArtFit fit, Vector3 targetCenter, Vector3 targetSize)
        {
            if (!TryMeasure(instance, null, out Bounds placed))
            {
                return;
            }

            Vector3 wanted = targetCenter;

            if (fit == ArtFit.Hauteur || fit == ArtFit.Volume)
            {
                wanted.y = targetCenter.y - (targetSize.y * 0.5f) + (placed.size.y * 0.5f);
            }

            instance.transform.position += wanted - placed.center;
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

        private static float Safe(float scale) => Mathf.Abs(scale) > Epsilon ? scale : 1f;
    }
}
