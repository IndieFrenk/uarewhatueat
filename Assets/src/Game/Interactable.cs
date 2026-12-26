using UnityEngine;

/// <summary>Qualsiasi cosa si usa con E guardandola (porte, specchio, TV, cassa, NPC...).</summary>
public abstract class Interactable : MonoBehaviour
{
    public abstract string Prompt { get; }
    public virtual bool CanInteract => true;
    /// <summary>Si può usare anche con un prodotto in mano (porte, Giulia).</summary>
    public virtual bool UsabileConOggetto => false;
    public abstract void Interact();
    /// <summary>Va tenuto premuto: la scritta lo dice e il cerchio si riempie fino ad Avanzamento 1.</summary>
    public virtual bool Tenuto => false;
    public virtual float Avanzamento => 0;
    /// <summary>Il gesto che fanno le braccia: le persone si salutano, il resto si tocca.</summary>
    public virtual Gesto Gesto => GetComponent<VillageFigure>() ? Gesto.Saluta : Gesto.Tocca;
}
