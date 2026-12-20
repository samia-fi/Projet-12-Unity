Robot Nettoyeur Autonome 3D — Simulation et Évaluation (Unity 6)

Simulation 3D d'un robot aspirateur autonome évoluant dans un appartement multi-pièces meublé (34,22 m² nettoyables) comportant un escalier descendant (zone de vide). Ce projet met en œuvre une architecture logicielle modulaire : perception par capteurs locaux, sécurité anti-chute et anti-collision, cinq stratégies de navigation, gestion énergétique avec retour automatique à la station de recharge, ainsi qu'un protocole expérimental automatisé avec export CSV.

Table des matières

1. Fonctionnalités principales
2. Architecture du projet
3. Prérequis et installation
4. Guide d'utilisation et commandes
5. Protocole expérimental et résultats (CSV)
6. Auteurs

Fonctionnalités principales

• Perception et sécurité :
	• 3 capteurs laser frontaux (avant, gauche -32°, droite +32°) et 1 bumper physique pour la détection et l'évitement d'obstacles.
	• 2 capteurs de vide verticaux à l'avant empêchant toute chute dans l'escalier.
	• Systèmes intégrés Anti-Stuck (manœuvre de dégagement automatique en cas de blocage) et Anti-Stagnation (relance d'exploration vers de nouvelles zones).
• Stratégies de nettoyage (ICleaningStrategy) :
	• RandomBounce : Déplacement aléatoire avec rebonds angulaires après collision.
	• Spiral : Exploration en spirale croissante à partir d'une zone dégagée.
	• WallFollow : Suivi de contour des murs et meubles à distance constante.
	• Rows : Balayage méthodique en lignes parallèles (aller-retour).
	• SmartCleaning (extension) : Planification globale par recherche de chemin A* sur la grille de couverture.
• Gestion d'énergie et station de recharge :
	• Consommation proportionnelle à la distance parcourue (%/m), calculée dans FixedUpdate afin d'être indépendante de la cadence d'affichage.
	• Déclenchement automatique du retour vers ChargingStation sous le seuil critique de 15 % via mémorisation de chemin (breadcrumbs) et évitement d'obstacles.
	• Recharge progressive à l'arrêt jusqu'à 100 %, suivie d'une reprise automatique du nettoyage sans perte de la couverture acquise.
• Interface et visualisation :
	• Grille de couverture dynamique en temps réel (3 422 cellules de 0,10 m x 0,10 m).
	• Caméra multi-vues (Vue Plafond / Vue Drone en plongée avec évitement de murs), faisceaux lasers visibles en temps réel, traînée de trajectoire (TrailRenderer), témoin lumineux d'état sur la station et notifications sonores.

Architecture du projet

Chaque script possède une responsabilité unique et découplée :
Afficher le code
Télécharger le diagramme au format SVG

Prérequis et installation

• Moteur : Unity 6 (6000.3.x LTS) — API moderne (Rigidbody.linearVelocity, FindFirstObjectByType).
• Installation :
	1. Cloner le dépôt ou extraire l'archive dans un chemin court (exemple : C:\Projet12_RobotNettoyeur) afin d'éviter la limite Windows de 260 caractères.
	2. Ouvrir Unity Hub, cliquer sur Add puis Add project from disk et sélectionner le dossier racine.
	3. Ouvrir la scène Assets/Scenes/RobotCleanerScene.unity et lancer le mode Play.

Guide d'utilisation et commandes


Contrôles clavier (Mode Manuel)


Touche	Action
Z / Q / S / D ou Flèches
	Déplacer et orienter le robot manuellement
Espace
	Arrêt immédiat du robot

Contrôles clavier (Mode Manuel)Exporter vers Sheets

Panneaux d'interface en jeu

• Panneau haut gauche : Suivi en direct du pourcentage de couverture, des cellules nettoyées (3 422 au total), de la surface (34,22 m²) et bouton de réinitialisation.
• Barre haut centre : Bascule entre Cam : Plafond et Cam : Drone, activation des Lasers et des effets Sonores.
• Panneau droit : Sélection de la stratégie, activation de l'Anti-Stagnation, démarrage/arrêt, suivi de l'état, niveau de batterie et lancement des séries expérimentales.

Protocole expérimental et résultats (CSV)

Le protocole automatisé exécute 20 essais contrôlés (4 stratégies officielles x 5 graines aléatoires 1..5 x 600 s simulées à Time.timeScale = 5, avec Anti-Stagnation désactivé afin de mesurer les performances intrinsèques de chaque algorithme).
• Emplacement de l'export : Application.persistentDataPath/results.csv (accessible directement via le bouton Ouvrir dossier CSV dans l'interface).
• Format : strategie,graine,couverture,temps,batterie

Synthèse des performances obtenues (600 s simulées)


Stratégie	Couverture moyenne	Écart-type	Temps moyen	Batterie finale moyenne
WallFollow
	12,55 %	± 1,96 %	600,00 s	50,62 %
Rows
	11,72 %	± 1,87 %	600,00 s	44,60 %
Spiral
	11,40 %	± 5,10 %	600,00 s	28,39 %
RandomBounce
	11,23 %	± 2,16 %	600,00 s	45,10 %

Synthèse des performances obtenues (600 s simulées)Exporter vers Sheets

Analyse des résultats

Sans assistance Anti-Stagnation, les stratégies purement locales plafonnent autour de 11 % à 13 % de la surface totale multi-pièces en 10 minutes simulées, en raison du temps passé dans la pièce de départ. Aucun essai n'a atteint 0 % de batterie : le retour automatique sous 15 % et la recharge complète à la station ont fonctionné de manière fiable sur l'ensemble des 20 simulations.

Auteurs

Projet réalisé en binôme dans le cadre du module de Simulation et Intelligence Artificielle (Projet 12 — Robot Nettoyeur).
