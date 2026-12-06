using System;
namespace BloodyHell.Interface { public interface IHealthDisplaySource { float CurrentHealth { get; } float MaxHealth { get; } event Action<float, float> OnHealthChanged; } }
