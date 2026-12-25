using UnityEngine;

/// <summary>Qualsiasi cosa si usa con E guardandola (porte, specchio, TV, cassa, NPC...).</summary>
public abstract class Interactable : MonoBehaviour
{
    public abstract string Prompt { get; }
    public virtual bool CanInteract => true;
    /// <summary>Si può usare anche con un prodotto in mano (porte, Giulia).</summary>
    public virtual bool UsabileConOggetto => false;
    public abstract void Interact();
}
