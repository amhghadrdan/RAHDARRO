using UnityEngine;
using UnityEngine.UI;

namespace EscapeWay.Presentation
{
    internal sealed class PortalCourtyard : MonoBehaviour
    {
        private static readonly int Opening = Shader.PropertyToID("_Opening");
        private static readonly int Wide = Shader.PropertyToID("_Wide");
        private static readonly int Seconds = Shader.PropertyToID("_Seconds");
        private RawImage artwork;
        private Material surface;
        private Texture2D portrait, landscape;
        private Transform stage;
        private Light rim;

        public MenuCharacter Character { get; set; }

        public static PortalCourtyard Build(Transform parent)
        {
            var view = parent.gameObject.AddComponent<PortalCourtyard>();
            view.artwork = PortalTheme.Background(parent, "Home");
            view.portrait = (Texture2D)view.artwork.texture;
            view.landscape = PortalTheme.Texture("HomeWide");
            var shader = Resources.Load<Shader>("PortalTheme/CourtyardSurface");
            if (shader != null && shader.isSupported)
            {
                view.surface = new Material(shader) { name = "Living courtyard" };
                view.artwork.material = view.surface;
            }
            return view;
        }

        public void Frame(bool wide)
        {
            PortalTheme.SetPicture(artwork, wide && landscape != null ? landscape : portrait);
            if (surface == null) return;
            // Texture UV measurements follow the inner masonry, including its flat threshold.
            surface.SetVector(Opening, wide && landscape != null
                ? new Vector4(.546f, .589f, .105f, .162f)
                : new Vector4(.494f, .553f, .132f, .115f));
            surface.SetFloat(Wide, wide && landscape != null ? 1 : 0);
        }

        private void Update()
        {
            float seconds = Time.unscaledTime;
            if (surface != null) surface.SetFloat(Seconds, seconds);

            var actor = Character != null ? Character.Actor : null;
            var actorStage = actor != null ? actor.transform.parent : null;
            if (actorStage != stage)
            {
                stage = actorStage;
                rim = stage != null ? stage.Find("WarmRim")?.GetComponent<Light>() : null;
            }
            if (rim == null) return;
            float pulse = .5f + .5f * Mathf.Sin(seconds * 1.65f);
            rim.color = Color.Lerp(new Color(.54f, .87f, .97f), new Color(.26f, .98f, 1f), pulse);
            rim.intensity = .55f + .36f * pulse;
        }

        private void OnDestroy()
        {
            if (surface != null) Destroy(surface);
        }
    }
}
