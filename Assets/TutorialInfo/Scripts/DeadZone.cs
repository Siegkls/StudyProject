using UnityEngine;
using UnityEngine.SceneManagement;

public class DeathZone : MonoBehaviour
{
    public static bool isRespawning = false;

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<FirstPersonController>() != null)
        {
            isRespawning = true;

            SceneManager.LoadScene(
                SceneManager.GetActiveScene().name
            );
        }
    }
}