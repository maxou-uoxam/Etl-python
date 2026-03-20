# ETL Manager — Remplacement SSIS

Application Windows WPF moderne pour créer et gérer des pipelines ETL, en remplacement de SSIS.

## Architecture

```
EtlManager.sln
├── src/
│   ├── EtlManager.Core          # Modèles, interfaces, DTOs (partagés)
│   ├── EtlManager.Data          # EF Core + SQLite (repositories)
│   ├── EtlManager.Business      # Services métier, génération de code
│   └── EtlManager.UI            # Application WPF (MVVM, Material Design)
└── tests/
    └── EtlManager.Tests         # Tests unitaires (xUnit + FluentAssertions)
```

## Stack technique

| Composant | Technologie |
|-----------|------------|
| UI | WPF .NET 8 + Material Design Themes |
| Architecture | MVVM + CommunityToolkit.Mvvm |
| DI | Microsoft.Extensions.DependencyInjection |
| ORM local | Entity Framework Core 8 + SQLite |
| SQL Server | Microsoft.Data.SqlClient |
| CSV | CsvHelper |
| YAML | YamlDotNet |
| Logs | Serilog |
| Éditeur code | AvalonEdit |
| Tests | xUnit + FluentAssertions + Moq |

## Pipeline ETL en 6 étapes

```
[CSV Source]
    ↓  Étape 1: Ingestion + Analyse
[sta.* ] ← Staging (VARCHAR 4000, TRUNCATE avant load)
    ↓  Étape 2: Chargement Staging
[ods.*]  ← ODS (typage, transformations SQL/Python, calculs)
    ↓  Étape 3: Transformation ODS
[dim.*]  ← Dimensions (INSERT ou MERGE/UPSERT avec SK auto)
    ↓  Étape 4: Dimensions
[fact.*] ← Table de faits (jointures SK automatiques)
    ↓  Étape 5: Faits
[Archivage + Logs]
    ↓  Étape 6: Post-traitement
```

## Prérequis

- Windows 10/11
- Visual Studio 2022 17.8+
- .NET 8 SDK
- SQL Server (pour les bases cibles)

## Installation

```bash
git clone <repo>
cd EtlManager
# Ouvrir EtlManager.sln dans Visual Studio
# Définir EtlManager.UI comme projet de démarrage
# Ctrl+F5 pour lancer
```

La base SQLite locale est créée automatiquement dans :
`%LOCALAPPDATA%\EtlManager\etl-manager.db`

## Structure des projets générés

```
projects/
└── {project-name}/
    ├── project.yaml              # Configuration principale (Git-friendly)
    ├── transformations/
    │   ├── staging/load_staging.sql
    │   ├── ods/transformations.sql
    │   └── dwh/
    │       ├── dimensions/dim_{name}.sql
    │       └── facts/fact_{name}.sql
    ├── schemas/
    │   ├── staging_tables.json
    │   ├── ods_tables.json
    │   └── dwh_tables.json
    └── documentation/
        ├── data_lineage.md
        ├── metrics.json
        └── schema_diagram.mmd
```

## Fonctionnalités principales

- **Gestion projets** : CRUD complet, multi-environnements (DEV/PREPROD/RECETTE/PROD)
- **Wizard 7 étapes** : Assistant de création guidé
- **Génération SQL** : CREATE TABLE, BULK INSERT, MERGE, INSERT avec casting automatique
- **Documentation auto** : Data lineage, dictionnaire données, diagramme Mermaid
- **Export YAML** : Configurations Git-friendly pour CI/CD
- **Thèmes** : Mode sombre/clair (Material Design)
- **Sécurité** : Chiffrement AES-256 des mots de passe SQL Server

## Raccourcis clavier

| Raccourci | Action |
|-----------|--------|
| `Ctrl+N` | Nouveau projet |
| `Ctrl+F` | Recherche globale |
| `Ctrl+S` | Sauvegarder |
| `F5` | Exécuter pipeline |
