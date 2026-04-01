using TMPro;
using UnityEngine;

namespace Source.Clicker
{
    public class ClickerView : MonoBehaviour
    {
        [field: SerializeField] public Canvas Canvas { get; private set; }
        [field: SerializeField] public TMP_Text GoldLabel { get; private set; }
        [field: SerializeField] public TMP_Text EnergyLabel { get; private set; }
        [field: SerializeField] public EarnButtonView EarnButtonView { get; private set; }
        [field: SerializeField] public RectTransform CoinFlyPrefab { get; private set; }
    }
}
