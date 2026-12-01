using UnityEngine;

namespace EscapeWay.Infrastructure
{
    [CreateAssetMenu(menuName = "Escape Way/Character")]
    public sealed class CharacterDefinition : ScriptableObject
    {
        public string id, displayName;
        [HideInInspector] public int bombDamage = 50; // Legacy metadata; never used by gameplay.
        public GameObject model;
        public Sprite portrait, defeat;
        public Vector3 modelEuler;
    }
}
