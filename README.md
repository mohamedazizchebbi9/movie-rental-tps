# MovieRental : TP4 ASP.NET Core

Frameworks de développement, GL3 2026-2027. Mohamed Aziz Chebbi, travail individuel (pas de binôme).

- **Compte rendu (Q1 à Q11, SQL, captures)** : [`docs/compte-rendu-TP4.pdf`](docs/compte-rendu-TP4.pdf)
- `MovieRental/` : l'application (contrôleurs, services, repositories, Identity)
- `MovieRental.Demos/` : reproduit les erreurs de Q1, Q4, Q5 et Q10 et affiche le SQL généré
- `docs/traces/` : sorties brutes des tests
- Les TP1, TP2 et TP3 sont sur la branche `tp1-tp2-tp3` (le TP1 est inclus dans le projet du TP2)

## Lancer l'application

Prérequis : SDK .NET 10, SQL Server LocalDB, MongoDB sur `localhost:27017`.

```bash
cd MovieRental
dotnet user-secrets set "Admin:Email" "admin@movierental.test"
dotnet user-secrets set "Admin:Password" "<8 caractères, majuscule, minuscule, chiffre>"
dotnet run --launch-profile http
```

En développement, les trois bases SQL sont créées et migrées au démarrage. L'application est sur <http://localhost:5149>.

Démonstrations : `dotnet run --project MovieRental.Demos` (bases `*_TP4_Demo`, recréées à chaque exécution).
