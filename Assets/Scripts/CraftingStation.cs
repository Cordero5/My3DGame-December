using UnityEngine;

public class CraftingStation : MonoBehaviour
{
    // Transforms any sorted material into a reused product:
    // Plastic -> Plant Pot (+20), Paper -> Recycled Paper (+20), Metal -> Metal Container (+20)
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (GameManager.instance != null && GameManager.instance.gameOver) return;

        var player = other.GetComponent<PlayerController>();
        if (player == null) return;

        var bottle = player.GetCarriedBottle();
        if (bottle == null) return;

        var bottleScript = bottle.GetComponent<Bottle>();
        if (bottleScript == null) return;

        WasteType t = bottleScript.wasteType;
        Destroy(bottle);
        player.ClearCarried();
        GameManager.instance.RegisterCrafted(t); // adds score + shows product
        GameManager.instance.BottleRemoved();    // counts toward cleanup
    }
}
