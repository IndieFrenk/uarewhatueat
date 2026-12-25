using UnityEngine;

/// <summary>Qualsiasi cosa si usa con E guardandola (porte, specchio, TV, cassa, NPC...).</summary>
public abstract class Interactable : MonoBehaviour
{
    public abstract string Prompt { get; }
    public virtual bool CanInteract => true;
    /// <summary>Si può usare anche con un prodotto in mano (porte, Giulia).</summary>
    public virtual bool UsabileConOggetto => false;
    public abstract void Interact();
    /// <summary>Il gesto che fanno le braccia: le persone si salutano, il resto si tocca.</summary>
    public virtual Gesto Gesto => GetComponent<VillageFigure>() ? Gesto.Saluta : Gesto.Tocca;
}
