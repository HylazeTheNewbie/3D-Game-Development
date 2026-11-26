using UnityEngine;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Contract for objects in the vascular environment that can be interacted with (e.g. fibrin switches, consoles, valves).
    /// </summary>
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        Transform InteractionTransform { get; }

        bool CanInteract(IEntity interactor);
        void Interact(IEntity interactor);
    }
}
