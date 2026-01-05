using UnityEngine;
using UnityEngine.UI;

public class UIHealthBinder : MonoBehaviour
{
    public Health target;
    public Slider slider;

    void Start()
    {
        if (target == null || slider == null) return;

        slider.minValue = 0;
        slider.maxValue = target.maxHP;
        slider.value = target.currentHP;
    }

    void Update()
    {
        if (target == null || slider == null) return;
        slider.value = target.currentHP;
    }
}
