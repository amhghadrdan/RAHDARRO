using EscapeWay.Domain;
using UnityEngine;

namespace EscapeWay.Presentation
{
    internal static class CampaignArtwork
    {
        private const string Directory = "CampaignArt/";

        private static readonly string[] WorldNames = { "Forest", "Volcano", "Ice", "Shadow", "Neon" };
        private static readonly Vector2[] GateFocus =
        {
            new Vector2(.55f, .52f), new Vector2(.55f, .53f), new Vector2(.54f, .55f),
            new Vector2(.53f, .55f), new Vector2(.51f, .55f)
        };
        private static readonly Color[] WorldAccents =
        {
            new Color(.57f, 1f, .70f), new Color(1f, .66f, .43f), new Color(.58f, .89f, 1f),
            new Color(.91f, .71f, 1f), new Color(.40f, 1f, .92f)
        };

        public static Texture2D World(CampaignEnvironment environment) =>
            Load(WorldNames[(int)environment]) ?? PortalTheme.World(environment);

        public static Texture2D Stage(int number) =>
            Load($"Stage{number:00}") ?? PortalTheme.World((CampaignEnvironment)((number - 1) / 2));

        public static Texture2D Shop => Load("ShopWide") ?? PortalTheme.Texture("Shop");
        public static Texture2D ShopPortrait => Load("ShopPortrait") ?? PortalTheme.Texture("Shop");
        public static Vector2 WorldFocus(CampaignEnvironment environment) => GateFocus[(int)environment];
        public static Color Accent(CampaignEnvironment environment) => WorldAccents[(int)environment];

        private static Texture2D Load(string name) => Resources.Load<Texture2D>(Directory + name);
    }
}
