namespace MovieRental.Services;

// Résultat d'une opération métier : succès, ou message à afficher à l'utilisateur.
public record OperationResult(bool Success, string? Error = null)
{
    public static readonly OperationResult Ok = new(true);
    public static OperationResult Fail(string error) => new(false, error);
}
