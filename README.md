# TP1, TP2 et TP3 : ASP.NET Core MVC

Frameworks de développement, GL3 2026-2027. Mohamed Aziz Chebbi, travail individuel (pas de binôme).

| TP | Dossier | Contenu |
|---|---|---|
| TP1 et TP2 | `TP2/MyMvcApp` | Le TP2 a été réalisé directement dans le projet du TP1 : ce dossier contient donc les deux. |
| TP3 | `TP3/MyMvcApp` | Services, ViewModels, abonnements et données initiales (seed) |

Le TP4 et son compte rendu sont sur la branche `tp4`.

## Lancer un projet

Prérequis : SDK .NET 10, outil `dotnet-ef`, SQL Server LocalDB, MongoDB sur `localhost:27017`.

```bash
cd TP3/MyMvcApp        # ou TP2/MyMvcApp
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```
