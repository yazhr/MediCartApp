using System;

namespace MediCartApp.Entity
{
    // 'readonly record struct' is C# 12's lightweight, immutable value type.
    // Once created, its Amount and Currency cannot be changed (satisfying the immutable value type requirement).
    public readonly record struct Money(decimal Amount, string Currency = "INR")
    {
        // Formats the money value cleanly when printed, e.g., "INR 25.00"
        public override string ToString() => $"{Currency} {Amount:F2}";
    }
}