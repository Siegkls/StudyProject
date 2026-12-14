
using UnityEngine;

public class Crystal : MonoBehaviour
{
    [Header("Эффект подбора")]
    public ParticleSystem collectEffect;

    private bool collected = false;

    void OnTriggerEnter(Collider other)
    {
        if (collected)
            return;

        if (other.TryGetComponent(out Collector collector))
        {
            collected = true;

            collector.AddCrystal();

            if (collectEffect != null)
            {
                Instantiate(
                    collectEffect,
                    transform.position,
                    Quaternion.identity
                );
            }

            Destroy(gameObject);
        }
    }
}
