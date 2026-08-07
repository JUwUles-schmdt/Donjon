using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// Écrit les champs sérialisés privés des composants posés par le montage. Passer par
    /// <see cref="SerializedObject"/> plutôt que par une affectation directe est ce qui fait que la
    /// valeur est réellement enregistrée dans la scène ou le prefab, et pas seulement dans l'objet
    /// en mémoire, qui serait perdu au rechargement.
    /// </summary>
    public static class EditorSerialization
    {
        /// <summary>
        /// Affecte une référence. Une valeur absente est signalée plutôt qu'écrite : un champ
        /// laissé à « None » ne se voit pas dans une scène de plusieurs milliers de lignes, et
        /// donne un jeu qui se lance et ne fait rien. C'est le cas d'un asset chargé avant une
        /// ouverture de scène, devenu une référence morte que Unity écrit comme vide.
        /// </summary>
        public static void SetReference(Object target, string fieldName, Object value)
        {
            if (value == null)
            {
                Debug.LogError($"Montage : {fieldName} de {target?.GetType().Name} reçoit une référence vide.");
                return;
            }

            Apply(target, fieldName, property => property.objectReferenceValue = value);
            VerifyReference(target, fieldName, value);
        }

        public static void SetString(Object target, string fieldName, string value)
        {
            Apply(target, fieldName, property => property.stringValue = value);
        }

        public static void SetBool(Object target, string fieldName, bool value)
        {
            Apply(target, fieldName, property => property.boolValue = value);
        }

        public static void SetInt(Object target, string fieldName, int value)
        {
            Apply(target, fieldName, property => property.intValue = value);
        }

        public static void SetFloat(Object target, string fieldName, float value)
        {
            Apply(target, fieldName, property => property.floatValue = value);
        }

        public static void SetEnum(Object target, string fieldName, int value)
        {
            Apply(target, fieldName, property => property.enumValueIndex = value);
        }

        public static void SetColor(Object target, string fieldName, Color value)
        {
            Apply(target, fieldName, property => property.colorValue = value);
        }

        /// <summary>
        /// Remplace le contenu d'une liste de valeurs d'énumération. Distincte de
        /// <see cref="SetArray"/>, qui n'écrit que des références : une énumération n'est pas un
        /// objet, et passer par le mauvais champ de <see cref="SerializedProperty"/> laisserait la
        /// liste à zéro sans rien signaler.
        /// </summary>
        public static void SetEnumArray(Object target, string fieldName, params int[] values)
        {
            Apply(target, fieldName, property =>
            {
                property.arraySize = values.Length;

                for (int i = 0; i < values.Length; i++)
                {
                    property.GetArrayElementAtIndex(i).enumValueIndex = values[i];
                }
            });
        }

        /// <summary>
        /// Écrit un masque de couches. Sérialisé comme un entier, d'où l'écriture sur
        /// <see cref="SerializedProperty.intValue"/> et non sur un champ dédié.
        /// </summary>
        public static void SetLayerMask(Object target, string fieldName, LayerMask value)
        {
            Apply(target, fieldName, property => property.intValue = value.value);
        }

        /// <summary>
        /// Remplace le contenu d'un tableau ou d'une liste de références. Une entrée absente est
        /// signalée pour la même raison qu'une référence simple, mais le reste de la liste est
        /// écrit : une arme manquante ne doit pas priver l'avatar des deux autres.
        /// </summary>
        public static void SetArray(Object target, string fieldName, IReadOnlyList<Object> values)
        {
            Apply(target, fieldName, property =>
            {
                property.arraySize = values.Count;

                for (int i = 0; i < values.Count; i++)
                {
                    if (values[i] == null)
                    {
                        Debug.LogError($"Montage : {fieldName}[{i}] de {target.GetType().Name} reçoit une référence vide.");
                        continue;
                    }

                    property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }
            });

            for (int i = 0; i < values.Count; i++)
            {
                if (values[i] != null)
                {
                    VerifyReference(target, $"{fieldName}.Array.data[{i}]", values[i]);
                }
            }
        }

        /// <summary>
        /// Relit ce qui vient d'être écrit. Unity refuse en silence certaines références — un asset
        /// déchargé par une ouverture de scène, par exemple — et laisse alors le champ à « None »
        /// sans rien signaler. Un montage qui produit une scène muette et inerte coûte des heures
        /// à diagnostiquer ; une erreur nommant le champ en coûte quelques secondes.
        /// </summary>
        private static void VerifyReference(Object target, string propertyPath, Object expected)
        {
            if (target == null)
            {
                // La cible absente a déjà été signalée par l'écriture ; ne pas la signaler deux fois.
                return;
            }

            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyPath);

            if (property != null && property.objectReferenceValue == expected)
            {
                return;
            }

            Debug.LogError(
                $"Montage : {propertyPath} de {target.GetType().Name} n'a pas retenu « {expected.name} ». "
                + "Un asset chargé avant l'ouverture de la scène ne survit pas à celle-ci : le recharger après.");
        }

        private static void Apply(Object target, string fieldName, Action<SerializedProperty> write)
        {
            if (target == null)
            {
                Debug.LogError($"Montage : impossible d'écrire {fieldName}, la cible est absente.");
                return;
            }

            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);

            if (property == null)
            {
                // Un champ renommé sans que le montage suive est un défaut de code, pas de données :
                // il doit se voir dans la console plutôt que de produire une scène à moitié câblée.
                Debug.LogError($"Montage : champ {fieldName} introuvable sur {target.GetType().Name}.");
                return;
            }

            write(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
