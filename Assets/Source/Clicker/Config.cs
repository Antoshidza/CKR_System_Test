using Source.Common.Optional;
using UnityEngine;

namespace Source.Clicker
{
    [CreateAssetMenu(fileName = "ClickerConfig", menuName = "Clicker/Config", order = 0)]
    public class Config : ScriptableObject
    {
        [field: Header("Energy")]
        [field: SerializeField] public double MaxEnergy { get; private set; }
        [field: SerializeField] public Option<double> InitialEnergy { get; private set; }
        [field: SerializeField] public float EnergyAutoRecoveryInterval { get; private set; }
        [field: SerializeField] public double EnergyAutoRecoveryAmount { get; private set; }
        
        [field: Header("Gold")]
        [field: SerializeField] public double InitialGold { get; private set; }
        
        [field: Header("Earn")]
        [field: SerializeField] public double GoldGainPerEarn { get; private set; }
        [field: SerializeField] public double EnergyWastePerEarn { get; private set; }
        [field: SerializeField] public float AutoEarnInterval { get; private set; }
    }
}