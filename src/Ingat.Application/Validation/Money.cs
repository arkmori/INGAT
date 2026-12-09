using System.Globalization;

namespace Ingat.Application.Validation;

/// <summary>Money is stored as whole centavos so no rounding errors appear. Shown as ₱28,500.00.</summary>
public static class Money
{
    public static string Format(long centavos) =>
        "₱" + (centavos / 100m).ToString("N2", CultureInfo.InvariantCulture);
}
