# Scoop the Poop

Jeu 3D pour PC et Mac : tu es agent d'entretien, tu nettoies des toilettes couvertes de crottes à la souris, et la paie achète de meilleurs outils. Ce dépôt contient le POC Unity : un tutoriel, vingt toilettes en quatre tournées de cinq salles (petit coin, café, station-service, salle de sport, festival), sept types de caca, cinq outils, des bottes et un robot.

Pendant le nettoyage, 40 % de la paie tombe petit à petit ; le reste arrive avec la chasse, et chaque tournée finie réveille un golem de caca, à démonter pour toucher la prime. En boutique, on peut aussi refaire une toilette pour la moitié de sa paie. À partir de la troisième toilette, on choisit un contrat : le normal, ou l'un des deux spéciaux tirés au sort parmi six, plus durs et mieux payés. La partie se sauvegarde toute seule entre deux toilettes.

## Lancer le jeu

1. Installe [Unity Hub](https://unity.com/download), connecte-toi et prends la licence gratuite Personal.
2. Récupère ce dépôt avec GitHub Desktop ou `git clone`.
3. Dans Unity Hub : **Add > Add project from disk**, puis choisis le dossier du dépôt.
4. Unity Hub propose d'installer la version **6000.3.20f1** (Unity 6.3 LTS) : accepte. Une autre version 6.3 convient aussi.
5. Ouvre le projet, puis appuie sur **Play** (le triangle en haut).

La scène `Assets/Scenes/Main.unity` est vide, c'est normal : le jeu se construit par le code au lancement.

Pour créer une version à partager : menu **Scoop the Poop > Créer le jeu pour Windows** ou **pour Mac**. Le résultat arrive dans `Builds/`. Pour viser l'autre système que le tien, ajoute son module dans Unity Hub.

## Commandes

| Action | Touche |
|---|---|
| Marcher | ZQSD, WASD ou flèches |
| Nettoyer | clic gauche maintenu |
| Changer d'outil | 1 à 5 ou molette |
| Montrer ce qui reste | F |
| Passer le tutoriel | T |
| Pause, réglage de la souris | Échap |

La brosse demande de frotter. Les autres outils demandent de rester sur la saleté. Un mauvais outil marche, à 20 % de sa vitesse. À 98 % de propreté, tire la chasse pour être payé.

## Où changer quoi

| Pour changer | Fichier |
|---|---|
| Rythme, outils, prix, paies, primes, contenu des toilettes | `Assets/Scripts/Core/Balance.cs` |
| Contrats : contraintes et bonus | `Assets/Scripts/Core/Contract.cs` |
| Golem : étapes, points, taille | `Assets/Scripts/Core/Golem.cs` |
| Couleurs, textures, formes des crottes et des outils | `Assets/Scripts/Core/Look.cs` |
| Salles, mobilier et lumière | `Assets/Scripts/Core/RoomModel.cs` |
| Sons et musique | `Assets/Scripts/Core/SoundBank.cs` |
| Textes et étapes du tutoriel | `Assets/Scripts/Core/Tutorial.cs` |
| Interface, écran « Comment jouer » | `Assets/Scripts/Game/Hud.cs` |

`Core` contient les règles et les formes, sans dépendre de Unity. `Game` les affiche et lit la souris et le clavier.

## Vérifier les règles sans Unity

Avec le SDK .NET 8 : `dotnet run -c Release --project Tests`. Un joueur simulé nettoie les vingt toilettes en achetant ses outils, et ses temps sont contrôlés. Pour aller plus vite, ajoute `regles`, `achats` ou un nom de contrat comme `Concrete` à la fin de la commande : une seule partie des contrôles tourne.

## Rendu

Le POC utilise le Built-in Render Pipeline, pris en charge par Unity 6.3 mais retiré de Unity 7. Les shaders de `Assets/Resources/Scoop` calculent eux-mêmes la lumière, ce qui doit faciliter le passage à URP.

La police VT323 est sous licence SIL OFL, voir `Assets/Resources/Scoop/VT323-OFL.txt`.
