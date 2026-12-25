using UnityEngine;

/// <summary>Resta solo perché la scena lo referenzia: la bottega si apre e si chiude dal cartello (Game/Natale/Cose.cs).</summary>
public class ShopManager : MonoBehaviour
{
    [Tooltip("Transform della porta del negozio")]
    public Transform shopDoorTransform;

    [Tooltip("Distanza massima dalla porta per aprire")]
    public float doorInteractionDistance = 3f;
}
