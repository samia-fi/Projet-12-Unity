Fiche de Validation — Points de Test (Projet 12 : Robot Nettoyeur)

Équipe : Binôme Projet 12
Environnement : Unity 6 (6000.3.x LTS) — Scène RobotCleanerScene.unity

État global du projet

• [x] Compilation propre : Aucune erreur de compilation dans la Console Unity (0 error), utilisation exclusive des API Unity 6 (Rigidbody.linearVelocity, FindFirstObjectByType).
• [x] Architecture modulaire : Un rôle unique par script (RobotMovement, RobotSensors, CoverageGrid, Battery, DockReturn, CleaningController, VisualProEffects et les stratégies ICleaningStrategy).

1. Déplacement physique et sécurité (RobotMovement & RobotSensors)

• [x] Contrôle physique réaliste : Le robot se déplace uniquement via Rigidbody dans FixedUpdate (aucune téléportation pendant la navigation normale) avec vitesses linéaire et angulaire bornées.
• [x] Collisions murs et meubles : Le robot ne traverse aucun mur ni meuble ; le bumper physique et les 3 capteurs frontaux (avant, gauche -32°, droite +32°) déclenchent l'arrêt ou l'évitement avant blocage.
• [x] Protection anti-chute (escalier) : À l'approche de l'escalier descendant, les capteurs de vide (cliffLeft / cliffRight) détectent l'absence de sol, bloquent immédiatement l'avance et permettent uniquement la rotation ou la marche arrière.
• [x] Manœuvre Anti-Stuck : En cas d'immobilité prolongée contre un obstacle, le robot exécute automatiquement une séquence recul + rotation aléatoire + dégagement.

2. Grille de couverture et métriques (CoverageGrid)

• [x] Discrétisation fidèle du sol : Génération automatique de 3 422 cellules navigables de 0,10 m x 0,10 m soit 34,22 m² nettoyables (excluant murs, meubles et escalier).
• [x] Mise à jour en direct : Le passage du robot marque les cellules en vert (CleanedCells) et met à jour en temps réel le pourcentage de couverture (0 % à 100 %) et la surface nettoyée (m²).
• [x] Réinitialisation propre : La fonction ResetCoverage() remet instantanément toutes les cellules à l'état non nettoyé (0,00 %).

3. Stratégies de nettoyage (ICleaningStrategy)

• [x] Random Bounce : Déplacement rectiligne avec rebonds angulaires aléatoires reproductibles via randomSeed.
• [x] Spiral : Trajectoire en spirale croissante dans les espaces dégagés avec bascule automatique en cas d'obstacle.
• [x] Wall Follow : Suivi cohérent le long des parois et contours de pièces.
• [x] Rows : Balayage structuré en bandes parallèles (aller-retour avec décalage latéral).
• [x] Smart Cleaning A* (Extension) : Planification de chemin par algorithme A* vers les zones non nettoyées les plus proches avec replanification dynamique en cas d'obstacle.

4. Énergie, batterie et station de recharge (Battery & DockReturn)

• [x] Consommation proportionnelle à la distance : La batterie reste stable à 100,0 % à l'arrêt (aucune dérive due aux micro-vibrations physiques) et diminue proportionnellement à la distance horizontale parcourue dans FixedUpdate (indépendant du FPS et de Time.timeScale).
• [x] Seuil critique (< 15 %) : Dès que le niveau passe sous 15 %, l'alerte Batterie faible se déclenche une seule fois, l'interface passe en rouge (FAIBLE) et le nettoyage s'interrompt proprement.
• [x] Retour automatique à la station : Le robot remonte son chemin mémorisé (breadcrumbs) vers ChargingStation tout en conservant la priorité absolue aux capteurs d'obstacles et de vide.
• [x] Recharge et reprise sans perte : Arrivé sur DockPoint, le robot s'immobilise (En charge), recharge progressivement jusqu'à 100,0 %, puis reprend automatiquement le nettoyage en conservant intégralement la couverture déjà réalisée.

5. Protocole expérimental et export CSV (CleaningController)

• [x] Exécution automatisée des 20 essais : Lancement enchaîné des 4 stratégies officielles x 5 graines (1 à 5) x 600 s simulées à Time.timeScale = 5 avec Anti-Stagnation désactivé et remise à zéro complète entre chaque essai (position, rotation, batterie 100 %, couverture 0 %).
• [x] Répétabilité : Deux exécutions avec la même graine (randomSeed) produisent un comportement déterministe et cohérent.
• [x] Export CSV conforme : Génération automatique du fichier results.csv contenant l'en-tête exact strategie,graine,couverture,temps,batterie et les 20 lignes formatées avec point décimal (CultureInfo.InvariantCulture).