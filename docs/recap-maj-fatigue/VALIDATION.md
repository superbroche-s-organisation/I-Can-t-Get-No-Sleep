# Validation — Mise à jour fatigue

État au **7 novembre 2026** pour les changements de `codex/progressive-fatigue` intégrés à la v2.0.0.

## Résultats vérifiés

| Vérification | Résultat |
| --- | --- |
| Lecture du modèle, de l'intégration et de la documentation récupérée | Effectuée. |
| Lanceur autonome de fatigue, sur ce PC | **39 vérifications réussies**, sans bibliothèques du jeu. |
| Présence des DLL de Stardew Valley et de SMAPI sur ce PC | Confirmée dans `E:\SteamLibrary\steamapps\common\Stardew Valley`. |
| Compilation du mod complet avec fatigue et barre | Réussie contre les DLL réelles de cette installation. |
| Suite automatisée complète | **605 vérifications réussies**, rendu GPU inclus, avec contrôles de configuration, de visibilité, de compte à rebours et de performances. |
| Rendu de la barre | Contrôlé sur le GPU avec les cadres natifs ; aperçu des paliers 1, 5 et 10 inspecté visuellement. |
| Partie réelle solo, dans un profil de test isolé | Sauvegarde à 6 h, apparition du malus à 18 h, texte du compte à rebours et bascule de la fatigue vérifiés. |
| Partie réelle multijoueur ou écran partagé | À vérifier. |

Les tests réussis sur les versions antérieures ne remplacent pas une validation de cette branche.

## Relancer les vérifications autonomes

Depuis la racine du dépôt, dans PowerShell, avec le SDK local déjà présent sur ce PC :

```powershell
$env:DOTNET_CLI_HOME = Join-Path $PWD '.tools\cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$dotnetPath = Join-Path $PWD '.tools\dotnet\dotnet.exe'

& $dotnetPath restore .\tests\fatigue-logic\ICGNS.Fatigue.Tests.csproj --configfile .\NuGet.Config
& $dotnetPath run --project .\tests\fatigue-logic\ICGNS.Fatigue.Tests.csproj --no-restore --configuration Release -p:UseSharedCompilation=false
```

Le fichier `NuGet.Config` explicite permet d'utiliser la configuration du dépôt. C'est la procédure qui a réussi ici. Sur un autre PC équipé du SDK .NET approprié, `dotnet` peut remplacer le chemin du SDK local.

Résultat obtenu :

```text
39 fatigue logic checks passed (no game libraries used).
```

Ces vérifications couvrent notamment : seuils de 12 h, délai de grâce, plafonds, répétition d'une même heure, temps accéléré, minuit, passage de 3000 à 0600, changement d'année, sommeil, épuisement, pause pendant désactivation, sauvegarde/rechargement, déconnexion, indépendance des joueurs, données invalides et culture française.

Elles ne chargent pas une sauvegarde du joueur et ne vérifient ni les effets natifs, ni leur rendu, ni une vraie connexion multijoueur.

## Compilation et suite complète

Commande utilisée pour la compilation complète et les contrôles, depuis la racine du dépôt :

```powershell
.\scripts\Build.ps1 -GamePath 'E:\SteamLibrary\steamapps\common\Stardew Valley' -RunTests -RunGraphicsTests
```

Cette commande compile contre les bibliothèques installées, exécute les contrôles complets et produit un paquet local dans `artifacts/`. Elle ne publie rien sur GitHub ou Nexus Mods.

Le paquet officiel est versionné `ICGNS-2.0.0.zip`. Les anciens paquets 1.3.0 gardent leur propre historique.

## Scénarios à vérifier en solo

Les cases cochées ont été vérifiées dans le profil de test solo.

- [ ] Sans nuit blanche préalable, dormir normalement : aucun effet de fatigue n'apparaît.
- [x] Première nuit blanche à 6 h, avec compteur démarré et aucun malus immédiat.
- [x] Aucun effet à 17 h 50. L'effet apparaît au palier 1 à 18 h.
- [ ] Deuxième aube sans sommeil : palier 2, réduction de 20 %, aucune récupération artificielle d'énergie et aucun double comptage de la transition.
- [ ] À 18 h après la deuxième nuit blanche : palier 3, réduction de 30 %, malus de vitesse programmé de 0,25.
- [ ] Atteindre les plafonds : réduction d'énergie limitée à 50 %, vitesse limitée à -2, même si le numéro de palier continue à monter.
- [ ] Observer les fractions de vitesse 0,25, 0,50 et 0,75, seules et avec un bonus de vitesse.
- [ ] Manger avec de la fatigue : énergie rendue dans la limite du plafond réduit ; niveau de fatigue conservé.
- [ ] Changer un bonus d'énergie : recalcul correct du malus, sans cumul à chaque rafraîchissement.
- [ ] Laisser l'horloge en pause : aucun temps de fatigue ajouté ; un changement d'option ou de bonus reste pris en compte.
- [ ] Sauvegarder/recharger à plusieurs paliers : progression et fraction d'intervalle conservées.
- [ ] Dormir réellement après plusieurs paliers : compteur effacé, effet retiré avant la récupération native.
- [ ] Provoquer un véritable évanouissement nocturne par épuisement : récupération conforme aux règles prévues et fatigue remise à zéro.
- [ ] Tester une énergie négative : le recalcul du plafond ne rend pas d'énergie.
- [ ] Désactiver le mod : effet retiré et compteur en pause ; réactiver sans finir une nuit : reprise du compteur.
- [ ] Terminer une nuit avec le mod désactivé : compteur effacé.
- [ ] Contrôler le nom, l'icône, l'infobulle et les notifications en français et en anglais.
- [ ] Vérifier en partie réelle que la barre reste cachée avant 18 h après la première nuit blanche et apparaît au palier 1.
- [ ] Cocher/décocher **Afficher la barre de fatigue** : affichage modifié, malus et compteur conservés ; préférence retrouvée après relance.
- [x] Le texte du compte à rebours indique le temps de jeu restant. Masquer cette ligne préserve le reste de l'infobulle.
- [x] Désactiver la fatigue retire l'effet et masque la jauge. La réactivation restaure le palier sans compter le temps écoulé pendant la désactivation.
- [ ] Contrôler l'alignement avec ou sans la jauge de vie, les différentes échelles d'interface et le survol.
- [ ] Après un vrai sommeil, vérifier la disparition de la barre ; au-delà du palier 10, vérifier le remplissage plein et le vrai niveau dans l'infobulle.

## Vente à l'aube et lieux particuliers

- [ ] Vente à 6 h désactivée : objets conservés et fatigue poursuivie.
- [ ] Vente à 6 h activée : vente native et fatigue poursuivie ; vendre ne doit pas être assimilé à dormir.
- [ ] Passage à 6 h dans la mine : étage et position conservés, effet de fatigue correctement réappliqué.
- [ ] Nuit avec montée de compétence ou événement nocturne : écrans natifs et progression cohérents.

## Multijoueur et écran partagé

### Correctif de synchronisation après la v2.0.0

Les tests de régression utilisent les objets et patches du jeu installé, avec des contextes d'hôte et d'invité simulés. Le bloc natif de récupération d'énergie de `Farmer.dayupdate` est exécuté pour reproduire la perte d'énergie après un coucher à 3 h et vérifier le correctif.

- Vérifiés automatiquement avec deux joueurs sur des cartes ou étages distincts, un invité recevant le passage au lendemain avant son tick de 6 h, et un dormeur attendant pendant que l'autre joue.
- Vérifiés automatiquement avec refus du saut de nuit si un joueur est éveillé, attente d'un paquet de sommeil retardé, annulation du sommeil, vrai évanouissement et passage automatique à 6 h.
- L'énergie, la santé et l'épuisement d'un joueur éveillé sont conservés dans son propre instantané. Le calcul de récupération des dormeurs est borné à l'horaire natif de 2 h. Les données de sauvegarde existantes conservent leur format.
- Une session coop avec deux clients reliés au réseau reste à effectuer. Les contextes simulés ne reproduisent pas tous les délais et changements de connexion.

- [ ] Deux joueurs avec des niveaux de fatigue différents : aucun partage involontaire du compteur ou de l'affichage.
- [ ] Un joueur dort pendant que l'autre reste éveillé : seule la dette du dormeur est remise à zéro.
- [ ] Déconnecter puis reconnecter un joueur : pas de fatigue supplémentaire pour la période hors ligne.
- [ ] Tester le passage au lendemain avec argent partagé, puis argent séparé.
- [ ] Tester les deux modes de vente à 6 h.
- [ ] Tester deux joueurs en écran partagé : effets, compteurs et notifications propres à chaque écran.

## Performance et autres rapports

- Deux recherches de chemin alternées vers des destinations bloquées provoquaient **239 520 tests de collision supplémentaires** sur 120 répétitions. Après correction, le moteur effectue seulement les deux recherches initiales pendant la fenêtre de cache. Les tests vérifient aussi l'expiration du cache et les trajets réussis.
- Avec Dynamic Dusk 1.3.0, Golden Hour Transitions 1.1.0 et Sunrise Transitions 1.0.0 compilés depuis les sources de leur auteur, la capture de la scène à 6 h est passée d'environ **83 ms à 2 ms** sur le même scénario solo. La sauvegarde et la reprise à la ferme se sont terminées correctement. [Sources des mods d'éclairage](https://github.com/ZeroXPatch/Projects-for-Nexus-Mod)
- Les mesures sur la ferme et en ville, en marchant et à l'arrêt, n'ont pas reproduit des saccades persistantes après 2 h. Le cas d'origine reste à vérifier sur la carte et la configuration du joueur concerné.
- [ ] Comparer les performances avec et sans l'effet de fatigue, en marchant et à l'arrêt, notamment dans une partie avec de nombreux mods.
- [ ] Vérifier que le rafraîchissement ne réapplique pas inutilement l'effet lorsqu'aucun malus ni bonus n'a changé.
- [ ] Traiter séparément les rapports d'éclairage nocturne et de pêche après 2 h.

## Paquet de release

La procédure de release impose des versions cohérentes, une compilation avec les DLL réelles, des tests complets et la validation du ZIP installable avant le tag. [Exigences du dépôt](../../AGENTS.md)
