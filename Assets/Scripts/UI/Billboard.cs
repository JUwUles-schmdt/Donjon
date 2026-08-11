using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Tourne un panneau du monde vers la caméra, à chaque fin d'image.
    ///
    /// Une inscription posée à plat dans la scène ne se lit que d'un seul bord : contournez-la et
    /// elle devient un trait, passez derrière et elle s'écrit à l'envers. Tout ce qui parle depuis
    /// le monde — la barre d'une pièce d'échecs, la trouvaille d'un coffre, le prisonnier d'une
    /// chaloupe — a besoin de la même chose, et l'écrivait jusqu'ici chacun dans son coin.
    ///
    /// En fin d'image et non dans <c>Update</c> : la caméra bouge avec le joueur, et s'orienter
    /// avant elle laisse le panneau en retard d'une image, ce qui se voit comme un tremblement dès
    /// qu'on tourne un peu vite.
    ///
    /// Il n'a rien à voir avec le réseau. Chaque machine a sa propre caméra, et c'est vers la sienne
    /// que chacun tourne son panneau : faire voyager cette rotation reviendrait à imposer à un
    /// joueur le point de vue de l'autre.
    /// </summary>
    [DisallowMultipleComponent]
    public class Billboard : MonoBehaviour
    {
        [Tooltip("Garde le panneau droit plutôt que de l'incliner vers une caméra en surplomb.")]
        [SerializeField] private bool _uprightOnly = true;

        private void LateUpdate()
        {
            Camera camera = Camera.main;

            if (camera == null)
            {
                return;
            }

            if (!_uprightOnly)
            {
                transform.rotation = camera.transform.rotation;
                return;
            }

            // Face au joueur mais toujours d'aplomb : un panneau qui s'incline pour suivre une
            // caméra levée ou baissée donne un texte penché, qu'on lit moins bien qu'un texte vu de
            // trois quarts.
            Vector3 away = transform.position - camera.transform.position;
            away.y = 0f;

            if (away.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(away.normalized, Vector3.up);
            }
        }
    }
}
