# Sculpt' Cake — Architecture logicielle

Projet Unity 6 (URP) — ESIEE Paris, E4.
Équipe : Thaïs Castillo, Jiden Ben Fadhel, India Cabo, Lucas Crespy.

L'architecture suit les deux design patterns demandés : **Singleton** pour les gestionnaires uniques, **Observer** (événements C# `static event`) pour la communication entre scripts. Un script de jeu annonce ce qui se passe ; les autres réagissent sans qu'il ait besoin de les connaître.

## Scènes du jeu

| Scène | Rôle |
|---|---|
| `UI-Menu-Principal` | Menu, choix du mode (Libre / Challenge), contributeurs |
| `Boutique` | Mode Challenge : un client arrive et passe commande (recette) |
| `Travail` | Préparation du gâteau : Sculptage → Glaçage → Déco |
| `UI-Score` | Mode Challenge : comparaison avec la recette, étoiles, temps |
| `UI-Creation` | Mode Libre : présentation de la création du joueur |
| `UI-Pause` | Pause, chargée par-dessus la scène en cours |

## Singleton

Chaque gestionnaire expose `public static X Instance { get; private set; }`.

| Classe | Portée | Création |
|---|---|---|
| `GameManager` | tout le jeu (`DontDestroyOnLoad`) | automatique (`RuntimeInitializeOnLoadMethod`) |
| `RecipeSelector` | tout le jeu | automatique, depuis `Resources/RecipeSelector` |
| `AudioManager` | tout le jeu | automatique, depuis `Resources/AudioManager` |
| `PauseManager` | tout le jeu | automatique |
| `BakeStepManager` | scène Travail | posé dans la scène |
| `ToolManager` | scène Travail | posé dans la scène |
| `FrostingManager` | scène Travail | posé dans la scène |
| `ToppingPlacer` | scène Travail | posé dans la scène |

Les singletons globaux se créent eux-mêmes au lancement : n'importe quelle scène peut être lancée seule pour la tester.

## Observer (événements)

| Événement | Émetteur | Abonnés |
|---|---|---|
| `GameManager.OnGameStateChanged` | `GameManager` | `TimerManager`, `BakeStepManager` |
| `RecipeSelector.OnRecipeChanged` | `RecipeSelector` | `RecipeViewer` |
| `NPCManager.OnCustomerArrived` | `NPCManager` | `BoutiqueOrderUI`, `GameAudioEvents` |
| `BakeStepManager.OnStepChanged` | `BakeStepManager` | `GameAudioEvents` |
| `BakeStepManager.OnBakeFinished` | `BakeStepManager` | `CakeJudge` (Challenge), `FreeModeTravail` (Libre) |
| `UnifiedMeshSplitter.OnCutPerformed` | système de découpe | `SculptToolsUI` (historique Annuler) |
| `MeshDeleter.OnPieceDeleted` | suppression d'un morceau | `SculptToolsUI`, `GameAudioEvents` |
| `SculptToolsUI.OnFreeCut` / `OnQuickShapeApplied` | panneau de sculpture | `GameAudioEvents` |
| `FrostingManager.OnFrostingApplied` | glaçage | `CakeJudge`, `GameAudioEvents` |
| `ToolManager.OnDecorationSelected` | choix d'une déco | `InventorySlotUI`, `GameAudioEvents` |
| `ToppingPlacer.OnToppingsChanged` | pose / retrait d'une déco | `GameAudioEvents` |
| `ScoreScreenUI.OnResultShown` | écran de score | `GameAudioEvents` |
| `CreationScreenUI.OnCreationShown` | écran de création | `GameAudioEvents` |

Exemple : l'audio. Aucun script de jeu ne joue de son. `GameAudioEvents` s'abonne aux événements ci-dessus et demande le son correspondant à `AudioManager`. Retirer l'audio ne demanderait de modifier aucun script de jeu.

Chaque abonnement (`+=` dans `OnEnable`) a son désabonnement (`-=` dans `OnDisable`).

## Brique technique : sculpture 3D du gâteau

Sans bibliothèque externe, uniquement l'API Unity.

| Partie | Scripts |
|---|---|
| Découpe de maillage : extrusion de forme libre, coupes planes, coque 3D | `UnifiedMeshSplitter`, `CuttingSolidBuilder`, `MeshSegmentDrawer`, `MeshDeleter`, `BoxMeshGenerator` |
| Faces de coupe sur n'importe quelle forme (décomposition en trapèzes, règle pair-impair) | `CrossSectionBuilder` |
| Réparation de l'orientation des faces (test de parité par lancer de rayons) | `MeshOrientationRepair`, `MeshRaycastUtils` |
| Formes rapides et outils du joueur, historique Annuler | `CakeSculptHelper`, `SculptToolsUI`, `CakeShapeSettings` |
| Comparaison avec la recette : volume (IoU par échantillonnage 3D), couleur (ΔE dans CIELAB), décorations (rappel / précision) | `CakeEvaluator`, `ShapeTargets`, `CakeJudge` |

## Organisation des dossiers

```
Assets/
  Scripts/          code du jeu
    Audio/          AudioManager, GameAudioEvents
    CakeCutting/    découpe et sculpture du gâteau
    Creation/       mode Libre (scène de fin)
    Evaluation/     comparaison avec la recette
    Inventory/      décorations
    Recipes/        recettes (ScriptableObject)
  Scenes/           les 6 scènes du jeu
  Recettes/         données des recettes et images
  Items/            interface et décorations
  Audio/            musiques et bruitages (générés, libres de droits)
  Resources/        prefabs chargés au lancement (RecipeSelector, AudioManager)
Tools/AudioGeneration/   scripts Python qui ont généré l'audio
```

## Conventions

- Les réglages des composants sont en `[SerializeField] private` : visibles dans l'Inspector, mais pas modifiables par les autres scripts.
- Les fichiers sont encodés en UTF-8.
- Les commentaires sont en français.
