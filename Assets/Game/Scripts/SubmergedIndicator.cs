using UnityEngine;

public class SubmergedIndicator : MonoBehaviour
{
    private void OnEnable()
    {
        TideController.OnTideChanged += UpdateIndicator;
    }

    private void UpdateIndicator(bool isLowTide)
    {
        gameObject.SetActive(!isLowTide);
    }

    private void OnDestroy()
    {
        TideController.OnTideChanged -= UpdateIndicator;
    }
}
