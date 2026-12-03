using System;
using System.Collections.Generic;
using UnityEngine;

namespace Skyfall.Core
{
    [Serializable]
    public sealed class CharacterDefinition
    {
        public string id;
        public string displayName;
        public Color color = Color.white;
        public Sprite portrait;
        public string emoji;
        public GameObject visualPrefab;
        [Min(0.1f)] public float speed = 5f;
        [Min(0f)] public float power = 3f;
        [Min(1f)] public float health = 100f;
        public string[] abilities = Array.Empty<string>();
    }

    // The catalog asset is the only place that defines playable characters.
    [CreateAssetMenu(menuName = "Skyfall/Characters/Registry", fileName = "CharacterRegistry")]
    public sealed class CharacterRegistry : ScriptableObject
    {
        [SerializeField] private CharacterDefinition[] characters = Array.Empty<CharacterDefinition>();
        public IReadOnlyList<CharacterDefinition> Characters => characters;

        public static CharacterRegistry Load()
        {
            var registry = Resources.Load<CharacterRegistry>("CharacterRegistry");
            if (registry == null) throw new InvalidOperationException("Falta Resources/CharacterRegistry.asset.");
            registry.Validate();
            return registry;
        }

        public CharacterDefinition GetCharacter(string id)
        {
            foreach (var character in characters)
                if (character.id == id) return character;
            throw new ArgumentException($"Personaje desconocido: {id}", nameof(id));
        }

        public void Validate()
        {
            if (characters == null || characters.Length == 0)
                throw new InvalidOperationException("El registro debe contener personajes.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var character in characters)
                if (character == null || string.IsNullOrWhiteSpace(character.id) ||
                    !ids.Add(character.id) || string.IsNullOrWhiteSpace(character.displayName) ||
                    character.speed <= 0 || character.health <= 0)
                    throw new InvalidOperationException("Registro de personajes inválido: revisa IDs, nombres y estadísticas.");
        }
    }
}
