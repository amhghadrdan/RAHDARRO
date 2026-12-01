using EscapeWay.Domain;
using UnityEngine;
using TMPro;

namespace EscapeWay.Infrastructure
{
    [CreateAssetMenu(menuName = "Escape Way/Game Catalog")]
    public sealed class GameCatalog : ScriptableObject
    {
        public CharacterDefinition[] characters;
        public VisualAssetCatalog visuals;
        public MatchBalance balance;
        public CampaignCatalog campaign;
        public GameObject campaignStagesUI, campaignCharactersUI, campaignShopUI, campaignResultUI;
        public BoardPresentationSettings presentation;
        public GameObject bombModel;
        public Sprite moveIcon, wallIcon, bombIcon, diceIcon, buttonSprite;
        public GameObject arenaModel, wallModelA, wallModelB;
        public Material[] characterMaterials;
        public Material arenaMaterial, wallMaterial;
        public TMP_FontAsset font;
        public Sprite panelSprite, circleSprite;
        [Header("Editable UI prefabs")]
        public GameObject settingsUI, victoryUI, defeatUI, pauseUI, rulesUI, creditsUI, loadingUI;
        public Sprite winArt, titleArt, mapArt, characterSelectArt;
        public AudioClip start,impact,lose;
        public AudioClip music, roll, move, wall, bomb, repair, turn, win, error;
    }
}
