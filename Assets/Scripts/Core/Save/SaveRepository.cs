using System;
using System.IO;
using UnityEngine;

namespace Donjon.Core.Save
{
    /// <summary>
    /// Écrit et relit la progression en JSON sur le disque local. Seul l'hôte s'en sert :
    /// la sauvegarde d'un joueur qui rejoint une partie n'est ni lue ni modifiée.
    /// Aucune erreur de lecture ne remonte au joueur : une sauvegarde illisible repart de zéro.
    /// </summary>
    public class SaveRepository
    {
        public const string DefaultFileName = "donjon-progression.json";

        private readonly string _filePath;

        public SaveRepository()
            : this(Path.Combine(Application.persistentDataPath, DefaultFileName))
        {
        }

        public SaveRepository(string filePath)
        {
            _filePath = filePath;
        }

        public string FilePath => _filePath;

        public bool Exists => File.Exists(_filePath);

        /// <summary>
        /// Relit la sauvegarde. Rend false quand le fichier est absent, vide ou illisible,
        /// à charge de l'appelant de repartir sur une progression neuve.
        /// </summary>
        public bool TryLoad(out SaveData data)
        {
            data = null;

            if (!File.Exists(_filePath))
            {
                return false;
            }

            string json;

            try
            {
                json = File.ReadAllText(_filePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"SaveRepository : lecture impossible de {_filePath} ({exception.Message}), progression neuve.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogWarning($"SaveRepository : {_filePath} est vide, progression neuve.");
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"SaveRepository : {_filePath} est illisible ({exception.Message}), progression neuve.");
                return false;
            }

            if (data == null)
            {
                Debug.LogWarning($"SaveRepository : {_filePath} ne contient pas de progression, progression neuve.");
                return false;
            }

            return true;
        }

        /// <summary>Écrit la sauvegarde. Appelée après un versement ou un achat, jamais à chaque image.</summary>
        public bool TrySave(SaveData data)
        {
            if (data == null)
            {
                return false;
            }

            try
            {
                string directory = Path.GetDirectoryName(_filePath);

                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(_filePath, JsonUtility.ToJson(data, true));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError($"SaveRepository : écriture impossible dans {_filePath} ({exception.Message}).");
                return false;
            }
        }

        /// <summary>Supprime la sauvegarde. Utile au montage et aux tests, jamais appelé en jeu.</summary>
        public void Delete()
        {
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
            }
        }
    }
}
