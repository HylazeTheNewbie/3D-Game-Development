using System;
using UnityEngine;

namespace BloodyHell.Interface
{
    /// <summary>
    /// Pluggable Interaction Component interface.
    /// Attached to entities (e.g. Player) that can detect and trigger interactables in the environment.
    /// </summary>
    public interface IInteractionComponent
    {
        IInteractable CurrentFocus { get; }
        bool HasFocus => CurrentFocus != null;
        float InteractionRange { get; }

        event Action<IInteractable> OnFocusChanged;

        bool TryInteract();
    }
}
