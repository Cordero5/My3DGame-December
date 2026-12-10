using UnityEngine;

// Rocks / coral that hurt the player on touch (with brief invincibility).
public class Obstacle : MonoBehaviour
{
    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        var player = hit.gameObject.GetComponent<PlayerController>();
        if (player != null) player.TryTakeDamage(gameObject.name);
    }
}
