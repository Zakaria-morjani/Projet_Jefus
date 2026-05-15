/// <summary>
/// Textes de dialogue du PNJ pour les trois quêtes.
/// Centralisés ici pour ne pas encombrer NPCInteract.
/// </summary>
public static class QuestDialogues
{
    public const string Q1Disponible      = "Aventurier ! Un Zombie dangereux rôde dans la région.\nVaincs-le pour prouver ta valeur !\nJe te récompenserai d'un bonus permanent !";
    public const string Q1Recompense      = "Bravo ! Tu as vaincu le Zombie.\nVoici ta récompense : +1 PA pour tous tes combats !";
    public const string Q1NouvelleMission = "Nouvelle mission : le Gobelin menace la région.\nVaincs-le et tu gagneras +5 dégâts permanent !";

    public const string Q2Recompense      = "Incroyable ! Tu as vaincu le Gobelin !\nTu as gagné +5 dégâts permanents.";
    public const string Q2NouvelleMission = "Le Roi des Zombies réclame ta tête. Oses-tu l'affronter ?";

    public const string Q3EnAttente  = "Le Roi des Zombies t'attend.\nEs-tu prêt à l'affronter ?";
    public const string Q3Terminee   = "Impressionnant ! Tu as vaincu le Roi des Zombies !\nTu as gagné +1 PA permanent !";
    public const string Q3Portail    = "Maintenant, traverse le portail et affronte le Roi des Champignons\npour défendre le village contre tous les monstres !";
}
