using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Palace
{
    // Makes a picture move by itself. The graphics chip does all the work, so a table full of moving cards costs the phone next to nothing.
    public sealed class LivingPicture : BaseMeshEffect
    {
        private static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        private static readonly HashSet<LivingPicture> showing = new HashSet<LivingPicture>();
        private static Shader shader;
        private static Texture2D bits;

        private float place; // where in its loop this one starts, so cards side by side don't move in step
        private Material worn;

        // Shows the picture at this Resources path, moving the way look says (null: it keeps still). shape: width over height.
        public static void Show(Image image, string path, LivingLook look, float shape = 1f)
        {
            var living = image.GetComponent<LivingPicture>();
            Material material = look != null && image.sprite != null ? MaterialFor(path, look, shape) : null;
            if (material == null)
            {
                if (living == null) return;
                living.worn = null;
                image.material = null;
                living.enabled = false;
                return;
            }
            if (living == null)
            {
                living = image.gameObject.AddComponent<LivingPicture>();
                living.place = Random.value;
            }
            living.worn = material;
            image.material = material;
            living.enabled = true;
            Moves(UIMotion.Enabled);
        }

        // Animations switched on or off in Settings.
        public static void Moves(bool on) => Shader.SetGlobalFloat("_LivingMoves", on ? 1f : 0f);

        private static Material MaterialFor(string path, LivingLook look, float shape)
        {
            if (made.TryGetValue(path, out Material m) && m != null) return m;
            if (shader == null) shader = Resources.Load<Shader>("Living/LivingPicture");
            if (shader == null || !shader.isSupported) return null;
            if (bits == null) bits = Resources.Load<Texture2D>("Living/drift");
            m = new Material(shader) { name = path };
            var relief = Resources.Load<Texture2D>(path + "_map");
            var light = Resources.Load<Texture2D>(path + "_light");
            if (relief != null) m.SetTexture("_Relief", relief);
            if (light != null) m.SetTexture("_Light", light);
            if (bits != null) m.SetTexture("_Bits", bits);
            m.SetFloat("_Shape", shape);
            look.Set(m);
            made[path] = m;
            return m;
        }

        // Lets go of everything browsed in the shop that isn't on show any more.
        public static void ReleaseUnused()
        {
            var inUse = new HashSet<Material>();
            foreach (var p in showing) if (p != null && p.worn != null) inUse.Add(p.worn);
            var gone = new List<string>();
            foreach (var m in made) if (m.Value == null || !inUse.Contains(m.Value)) gone.Add(m.Key);
            foreach (string path in gone)
            {
                if (made[path] != null) Destroy(made[path]);
                made.Remove(path);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            showing.Add(this);
        }

        protected override void OnDestroy()
        {
            showing.Remove(this);
            base.OnDestroy();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Channel();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            Channel();
        }

        // The canvas only passes on the extra numbers in ModifyMesh if it's asked to.
        private void Channel()
        {
            Canvas canvas = graphic != null ? graphic.canvas : null;
            if (canvas != null) canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive()) return;
            var v = new UIVertex();
            for (int i = 0; i < mesh.currentVertCount; i++)
            {
                mesh.PopulateUIVertex(ref v, i);
                v.uv1 = new Vector4(place, 0f, 0f, 0f);
                mesh.SetUIVertex(v, i);
            }
        }
    }
}
