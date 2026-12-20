Robot Nettoyeur Autonome 3D — Projet 12 (Unity 6)

Simulation 3D d'un robot aspirateur autonome évoluant dans un appartement multi-pièces meublé (34,22 m² nettoyables) comportant un escalier descendant (zone de vide). Le projet intègre des capteurs locaux, des mécanismes de sécurité anti-chute et anti-collision, cinq stratégies de nettoyage, la gestion complète de la batterie avec retour automatique à la station de recharge, ainsi qu'un protocole expérimental automatisé avec export CSV.

Prérequis et installation

• Moteur : Unity 6 (6000.3.x LTS) — API moderne (Rigidbody.linearVelocity, FindFirstObjectByType).
• Installation :
	1. Cloner le dépôt GitHub (ou extraire l'archive) dans un chemin court (ex. C:\Projet12_RobotNettoyeur) afin d'éviter la limite de 260 caractères de Windows.
	2. Ouvrir Unity Hub → Add → Add project from disk et sélectionner le dossier racine du projet.
	3. Ouvrir la scène principale : Assets/Scenes/RobotCleanerScene.unity.

How to Play (Guide d'utilisation)

1. Appuyer sur le bouton Play dans l'éditeur Unity.
2. Mode Manuel : Le robot démarre en mode manuel par défaut afin de tester librement les déplacements, les capteurs et la sécurité anti-chute devant l'escalier.
3. Mode Autonome :
	• Dans le panneau de droite (ROBOT CLEANER - STRATEGIES), choisir l'une des 5 stratégies (Random Bounce, Spiral, Wall Follow, Rows, ou Smart Cleaning A*).
	• Cocher ou décocher Anti-Stagnation (recommandé en utilisation normale pour faciliter le changement de pièce).
	• Cliquer sur Demarrer le nettoyage.
4. Cycle Énergie & Station de recharge :
	• La batterie diminue proportionnellement à la distance parcourue (1,5 %/m).
	• Dès que la batterie passe sous 15 % (ou en cliquant sur Test Batterie (14%)), le robot interrompt le nettoyage, retourne automatiquement sur ChargingStation, se recharge à l'arrêt jusqu'à 100 %, puis reprend le nettoyage sans effacer la couverture existante.
5. Protocole Expérimental (results.csv) :
	• Dans la section EXPERIENCES (20 ESSAIS) du panneau droit, cliquer sur 20 essais (600s) pour exécuter automatiquement les 20 simulations officielles (4 stratégies x 5 graines x 600 s simulées à Time.timeScale = 5, avec Anti-Stagnation désactivé).
	• Cliquer sur Ouvrir dossier CSV pour récupérer le fichier results.csv généré dans Application.persistentDataPath.

Controls (Commandes)


Clavier (Mode Manuel)


Touche	Action
Z / Flèche Haut
	Avancer
S / Flèche Bas
	Reculer
Q / Flèche Gauche
	Pivoter à gauche
D / Flèche Droite
	Pivoter à droite
Espace
	Arrêt immédiat du robot

Clavier (Mode Manuel)Exporter vers Sheets

Interface en jeu (Boutons)

• Barre haut centre :
	• Cam : Drone / Plafond : Basculer entre la vue d'ensemble plafond et la caméra drone embarquée en plongée.
	• Lasers : ON / OFF : Afficher ou masquer les 5 faisceaux laser des capteurs.
	• Son : ON / OFF : Activer ou couper les retours sonores (aspiration et alertes batterie).
• Panneau haut gauche : Réinitialisation manuelle de la grille de couverture (Reinitialiser la couverture).
• Panneau droit : Sélection de stratégie, activation Anti-Stagnation, démarrage/arrêt, bascule mode manuel, lancement des séries CSV et ouverture du dossier results.csv.

Known Bugs & Limitations (Bogues connus et limites)

1. Passage des portes étroites avec les stratégies purement réactives : Sans assistance Anti-Stagnation, les stratégies locales (RandomBounce, Spiral, Rows) peuvent passer un temps prolongé dans la pièce de départ avant de franchir une ouverture étroite (~0,80 m), plafonnant la couverture autour de 11 % à 13 % sur 600 s simulées (comportement attendu et analysé dans le rapport ; résolu en activant Anti-Stagnation ou en utilisant Smart Cleaning A*).
2. Chemin d'accès long sous Windows : L'extraction d'une archive complète dans un sous-dossier profond (ex. Téléchargements) peut déclencher l'erreur Windows 0x80010135 sur les fichiers cache Unity (Library/). L'utilisation du dépôt GitHub sans dossier Library/ ou l'extraction à la racine (C:\) contourne totalement ce problème.
3. Obstruction ponctuelle de la caméra Drone dans les angles très serrés : Bien que la caméra drone intègre un SphereCast anti-collision murale, un recul brusque du robot dans un coin étroit peut rapprocher brièvement la caméra du mur ; repasser en Cam : Plafond rétablit immédiatement une vue dégagée.
