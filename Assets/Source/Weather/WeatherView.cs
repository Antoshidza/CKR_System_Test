using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Source.Weather
{
    public class WeatherView : MonoBehaviour
    {
        [field: SerializeField] public TMP_Text MainLabel { get; private set; }
        [field: SerializeField] public RawImage Icon { get; private set; }

        public bool Visible
        {
            set 
            {
                MainLabel.gameObject.SetActive(value);
                Icon.gameObject.SetActive(value);
            }
        }
    }
}