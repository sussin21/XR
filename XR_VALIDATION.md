# Factory Campus · Vérifications XR du chapitre 6

La scène à présenter est `Assets/Scenes/FactoryCampus.unity`. L'établi de réception reprend l'exercice batterie, engrenage et clé dans le décor de la mission.

| Test | Vérifié dans l'éditeur | À essayer en mode Play |
| --- | --- | --- |
| Repère et caméra | Un XR Origin, une caméra active, un Audio Listener, échelle 1, repère Floor. | Bouger le casque simulé et chaque contrôleur. |
| Mains et grip | Les deux mains suivent les contrôleurs et ont une armature de 21 os chacune. Les clips ouvert et fermé ont été échantillonnés. | Activer successivement `[` et `]`. Maintenir `G` pour fermer puis rouvrir les deux mains. |
| Saisie | Trois pièces configurées avec colliders, gravité, mode Velocity Tracking et poses de prise. Les deux contrôleurs ont les masques de saisie proche et distante. | Saisir et relâcher chaque pièce cinq fois. Alterner saisie près de la table et visée à distance. |
| Ancrage | La matrice des masques donne trois paires compatibles sur neuf. Le voyant est éteint au départ. | Essayer les neuf couples. Remplir les trois logements, puis retirer une pièce et vérifier que le voyant s'éteint. |
| Locomotion | Déplacement à 1 m/s, rotation par pas de 45°, quatre zones de téléportation et rayon qui tient compte des obstacles. | Utiliser les sticks simulés. Tester trois arrivées, le refus d'une zone hors marquage et la collision contre un mur. |
| Borne | Collidant de sélection en mode Trigger, test de visée au centre positif et test hors écran négatif. | À l'accueil, viser la borne, appuyer sur la gâchette et choisir C-07. Suivre le repère d'étape. |

Pour les captures de réglages, sélectionner **XR Origin (Factory Campus)** pour le rig, **Atelier VR / Établi d'assemblage** pour les pièces et sockets, puis **Project Settings → XR Plug-in Management → XR Interaction Toolkit** pour le simulateur.
