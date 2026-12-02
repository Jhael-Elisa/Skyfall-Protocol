using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Skyfall.Survival
{
    [Serializable]
    public sealed class SaveSlot
    {
        public string itemId;
        public int amount;
    }

    [Serializable]
    public sealed class SaveNode
    {
        public string nodeId;
        public float remaining;
    }

    /// <summary>Estado completo de una partida del valle.</summary>
    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public Vector3 position;
        public float yaw;
        public float health = 100f;
        public float hunger = 100f;
        public float thirst = 100f;
        public List<SaveSlot> inventory = new();
        public List<SaveNode> nodes = new();
        public string savedAt;
    }

    /// <summary>
    /// Guardado en JSON dentro de <c>Application.persistentDataPath/Skyfall/save.json</c>.
    /// Es deliberadamente simple y sin estado global de partida para poder ampliarlo después.
    /// </summary>
    public static class SaveSystem
    {
        private const string FolderName = "Skyfall";
        private const string FileName = "save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FolderName, FileName);

        public static bool Exists => File.Exists(SavePath);

        public static bool Save(SaveData data)
        {
            if (data == null) return false;

            try
            {
                string directory = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                data.savedAt = DateTime.UtcNow.ToString("o");
                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[Skyfall] No se pudo guardar la partida: " + exception.Message);
                return false;
            }
        }

        public static bool TryLoad(out SaveData data)
        {
            data = null;
            if (!Exists) return false;

            try
            {
                string json = File.ReadAllText(SavePath);
                data = JsonUtility.FromJson<SaveData>(json);
                return data != null;
            }
            catch (Exception exception)
            {
                Debug.LogError("[Skyfall] No se pudo cargar la partida: " + exception.Message);
                data = null;
                return false;
            }
        }

        public static void Delete()
        {
            try
            {
                if (Exists) File.Delete(SavePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Skyfall] No se pudo borrar la partida: " + exception.Message);
            }
        }
    }
}
