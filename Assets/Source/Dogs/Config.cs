using UnityEngine;

namespace Source.Dogs
{
    [CreateAssetMenu(fileName = "DogsConfig", menuName = "Dogs/Config", order = 0)]
    public class Config : ScriptableObject
    {
        [field: SerializeField] public int BreedCount { get; private set; }
    }
}