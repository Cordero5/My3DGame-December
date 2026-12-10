using UnityEngine;

public class RecyclingBin : MonoBehaviour
{
    public WasteType acceptedWasteType = WasteType.Plastic;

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

        if (bottleScript.wasteType == acceptedWasteType)
        {
            GameManager.instance.AddScore(acceptedWasteType, 10);
            GameManager.instance.BottleRemoved();
            Destroy(bottle);
            player.ClearCarried();
            GameManager.instance.ShowMessage($"Correct! {acceptedWasteType} recycled. +10");
            Debug.Log($"Correct bin! {acceptedWasteType} recycled.");
        }
        else
        {
            GameManager.instance.ShowMessage($"Wrong bin! {bottleScript.wasteType} goes in the {bottleScript.wasteType} bin!");
            Debug.Log($"Wrong bin! Carrying {bottleScript.wasteType}, this bin takes {acceptedWasteType}.");
        }
    }
}
