# Factory Campus VR

Simulation de maintenance industrielle pour Unity **6000.6.2f1**, avec XR Interaction Toolkit **3.6.1**.

## Lancer la scène

1. Dans Unity Hub, ouvrir le dossier du projet.
2. Dans Unity, ouvrir `Assets/Scenes/FactoryCampus.unity`, puis cliquer sur **Play** et donner le focus à la vue **Game**.
3. Dans le simulateur, `Tab` alterne entre la vue FPS et la manipulation des périphériques. `[` sélectionne le contrôleur gauche, `]` le droit. Garder le mode **Controllers** pour piloter les mains visibles du personnage.
4. Viser une borne et appuyer sur `T` (gâchette) pour cliquer. `G` serre la poignée et saisit une pièce. `1` envoie le bouton principal pour les postes de maintenance hors écran. `IJKL` pilote le stick du contrôleur sélectionné. Le stick gauche déplace le joueur. Le stick droit gère la téléportation vers l'avant et les rotations de 45° sur les côtés.

Le simulateur est activé dans **Edit → Project Settings → XR Plug-in Management → XR Interaction Toolkit → Use XR Interaction Simulator in scenes**, avec **Instantiate In Editor Only**. L'établi d'assemblage se trouve à gauche de l'accueil. [Vérifications du chapitre 6](XR_VALIDATION.md)

Unity réinstalle les dépendances depuis `Packages/manifest.json` et `Packages/packages-lock.json`.

## Restaurer les animations Mixamo après un clone

Avant d'ouvrir un clone pour la première fois, placer les FBX téléchargés depuis Mixamo dans `Assets/FactoryCampus/Art/Mixamo`. Retirer le préfixe `X Bot@` et conserver les fichiers `.fbx.meta` déjà présents afin de préserver les références de l'Animator.

- `Standing Idle.fbx`
- `Walking.fbx`
- `Opening Door Inwards.fbx`
- `Standing Idle To Crouch.fbx`
- `Reaching Out.fbx`
- `Reaching Down.fbx` (ancienne animation facultative)

Les deux mains XR ont leurs propres animations dans `Assets/FactoryCampus/Art/XR Hands`. Consulter [les crédits](CREDITS_ASSETS.md) pour les modèles utilisés.
