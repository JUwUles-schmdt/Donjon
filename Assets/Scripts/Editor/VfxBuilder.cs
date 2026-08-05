using Donjon.Gameplay.Combat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// Monte les effets visuels du jeu : la traînée d'une lame, l'onde d'un impact.
    ///
    /// Un seul endroit pour les deux, alors qu'ils sont posés par deux constructeurs différents —
    /// la traînée sur l'avatar, l'onde sur l'alien. Ce qu'ils ont en commun n'est pas leur forme
    /// mais leur montage : un maillage vide que le composant remplit lui-même, un matériau
    /// translucide partagé, et un rendu éteint jusqu'au premier coup.
    /// </summary>
    public static class VfxBuilder
    {
        /// <summary>
        /// La traînée d'un coup d'arme, posée dans la main du joueur. Son ouverture est celle d'un
        /// coup ample : c'est l'inclinaison, réglée par l'arme portée, qui distingue une taille
        /// d'une fente.
        /// </summary>
        public static RingVfx BuildSweep(Transform parent)
        {
            RingVfx sweep = BuildRing(parent, "Sweep", "Sweep", Palette.Sweep);

            EditorSerialization.SetFloat(sweep, "_degrees", 120f);
            EditorSerialization.SetFloat(sweep, "_innerRadius", 0.55f);
            EditorSerialization.SetFloat(sweep, "_outerRadius", 1.9f);
            EditorSerialization.SetInt(sweep, "_segments", 20);
            EditorSerialization.SetFloat(sweep, "_seconds", 0.22f);
            EditorSerialization.SetFloat(sweep, "_scaleFrom", 0.85f);
            EditorSerialization.SetFloat(sweep, "_scaleTo", 1.15f);

            return sweep;
        }

        /// <summary>
        /// L'effet d'un coup d'estoc : un anneau qui s'ouvre autour du point visé, face au joueur.
        ///
        /// Il est dressé dans le plan de l'écran et non couché comme l'arc d'une taille, et c'est
        /// ce qui le rend visible : une arme qui frappe droit devant pousse son effet dans l'axe du
        /// regard, où un éventail à plat serait vu par la tranche — c'est-à-dire réduit à un trait.
        /// Ce qu'on voit d'une pointe qui rentre, c'est ce qu'elle écarte autour d'elle.
        /// </summary>
        public static RingVfx BuildThrust(Transform parent)
        {
            RingVfx thrust = BuildRing(parent, "Thrust", "Sweep", Palette.Sweep);

            // Dressé une fois pour toutes : le geste ne lui donne pas de roulis, contrairement à
            // l'arc, dont l'inclinaison change avec l'arme portée.
            thrust.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            thrust.transform.localPosition = new Vector3(0f, 0f, 1.1f);

            EditorSerialization.SetFloat(thrust, "_degrees", 360f);
            EditorSerialization.SetFloat(thrust, "_innerRadius", 0.12f);
            EditorSerialization.SetFloat(thrust, "_outerRadius", 0.42f);
            EditorSerialization.SetInt(thrust, "_segments", 28);
            EditorSerialization.SetFloat(thrust, "_seconds", 0.18f);
            EditorSerialization.SetFloat(thrust, "_scaleFrom", 0.3f);
            EditorSerialization.SetFloat(thrust, "_scaleTo", 1.5f);

            return thrust;
        }

        /// <summary>
        /// L'onde d'un impact au sol : un anneau complet qui part petit et s'ouvre en grand.
        /// Posé à hauteur de pied de ce qui la provoque, faute de quoi elle flotterait à mi-corps.
        /// </summary>
        public static RingVfx BuildShockwave(Transform parent, float footOffset, float radius)
        {
            RingVfx wave = BuildRing(parent, "Shockwave", "Shockwave", Palette.Shockwave);
            wave.transform.localPosition = new Vector3(0f, footOffset, 0f);

            EditorSerialization.SetFloat(wave, "_degrees", 360f);
            EditorSerialization.SetFloat(wave, "_innerRadius", radius * 0.62f);
            EditorSerialization.SetFloat(wave, "_outerRadius", radius);
            EditorSerialization.SetInt(wave, "_segments", 48);
            EditorSerialization.SetFloat(wave, "_seconds", 0.45f);
            EditorSerialization.SetFloat(wave, "_scaleFrom", 0.25f);
            EditorSerialization.SetFloat(wave, "_scaleTo", 1.1f);

            return wave;
        }

        /// <summary>
        /// Pose un effet vierge : pas de maillage, pas de collisionneur, un matériau translucide.
        ///
        /// Le maillage reste vide au montage parce que le composant le fabrique à son démarrage,
        /// depuis son ouverture et ses rayons. En écrire un ici obligerait à le régénérer à la main
        /// chaque fois qu'on change un de ces trois nombres.
        /// </summary>
        private static RingVfx BuildRing(Transform parent, string name, string role, Color color)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            EnsureComponent<MeshFilter>(go);
            MeshRenderer renderer = EnsureComponent<MeshRenderer>(go);
            renderer.sharedMaterial = MaterialBuilder.GetTransparent(role, color);

            // Un effet n'a pas d'ombre à porter : il n'a pas de volume, et la sienne trahirait
            // qu'il n'est qu'un morceau de plan.
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            return EnsureComponent<RingVfx>(go);
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }
    }
}
