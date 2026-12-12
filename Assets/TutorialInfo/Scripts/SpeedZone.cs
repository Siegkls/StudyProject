
using UnityEngine;

public class SpeedZone : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        FirstPersonController player =
            other.GetComponentInParent<FirstPersonController>();

        if (player != null)
        {
            player.SetSpeedMultiplier(2f);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        FirstPersonController player =
            other.GetComponentInParent<FirstPersonController>();

        if (player != null)
        {
            player.SetSpeedMultiplier(1f);
        }
    }
}
