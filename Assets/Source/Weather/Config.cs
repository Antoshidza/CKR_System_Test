using UnityEngine;

namespace Source.Weather
{
    [CreateAssetMenu(fileName = "WeatherConfig", menuName = "Weather/Config", order = 0)]
    public class Config : ScriptableObject
    {
        [field: SerializeField] public float RequestInterval { get; private set; }
    }
}