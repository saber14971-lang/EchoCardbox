using System.Collections.Generic;
using EchoCardbox.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace EchoCardbox.Presentation
{
    public sealed class DioramaBuilder
    {
        private readonly List<Material> _materials = new List<Material>();
        private readonly List<Sprite> _runtimeSprites = new List<Sprite>();
        private Transform _root;

        public Transform Build(RegionId region, Transform parent)
        {
            if (_root != null)
            {
                Object.Destroy(_root.gameObject);
            }
            for (int i = 0; i < _materials.Count; i++)
            {
                Object.Destroy(_materials[i]);
            }
            _materials.Clear();
            for (int i = 0; i < _runtimeSprites.Count; i++)
            {
                Object.Destroy(_runtimeSprites[i]);
            }
            _runtimeSprites.Clear();

            GameObject rootObject = new GameObject("Diorama_" + region);
            rootObject.transform.SetParent(parent, false);
            _root = rootObject.transform;

            ApplyAtmosphere(region);
            BuildCommonStage(region);

            switch (region)
            {
                case RegionId.Archive:
                    BuildArchive();
                    break;
                case RegionId.Garden:
                    BuildGarden();
                    break;
                case RegionId.Forge:
                    BuildForge();
                    break;
                default:
                    BuildBelfry();
                    break;
            }

            return _root;
        }

        public Transform BuildTitle(Transform parent)
        {
            if (_root != null)
            {
                Object.Destroy(_root.gameObject);
            }
            for (int i = 0; i < _materials.Count; i++)
            {
                Object.Destroy(_materials[i]);
            }
            _materials.Clear();
            for (int i = 0; i < _runtimeSprites.Count; i++)
            {
                Object.Destroy(_runtimeSprites[i]);
            }
            _runtimeSprites.Clear();

            GameObject rootObject = new GameObject("Diorama_Title");
            rootObject.transform.SetParent(parent, false);
            _root = rootObject.transform;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Hex("#0A1734");
            RenderSettings.fogDensity = 0.015f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Hex("#6C86B4") * 0.8f;
            RenderSettings.ambientEquatorColor = Hex("#31466C") * 0.74f;
            RenderSettings.ambientGroundColor = Hex("#0A1428") * 0.7f;

            Material wall = Mat("#0B1932", 0.06f, 0.16f);
            Material wallInset = Mat("#102542", 0.08f, 0.2f);
            Material floor = Mat("#152B47", 0.12f, 0.22f);
            Material trim = Mat("#9E6440", 0.5f, 0.42f);
            Material line = Mat("#2F6670", 0.18f, 0.28f, "#285B66", 0.2f);
            Material brass = Mat("#D89C4D", 0.66f, 0.5f, "#E6A954", 0.18f);
            Material gold = Mat("#EDB85A", 0.58f, 0.48f, "#FFE293", 0.32f);
            Material glow = Mat("#FFE293", 0.05f, 0.28f, "#FFE293", 1.65f);
            Material copper = Mat("#B87442", 0.62f, 0.5f);
            Material crimson = Mat("#8F2F45", 0.25f, 0.34f, "#CF4D55", 0.28f);
            Material bone = Mat("#E4D4B4", 0.06f, 0.28f, "#E4D4B4", 0.45f);
            Material blue = Mat("#27476F", 0.28f, 0.38f);

            Cube("Title Back Wall", new Vector3(0f, 3.2f, 4.8f), new Vector3(22f, 9.4f, 0.45f), wall);
            AddBackdrop("title", 4.5f);
            Cube("Title Floor", new Vector3(0f, -0.32f, 0f), new Vector3(18f, 0.62f, 8f), floor);
            Cube("Title Stage Lip", new Vector3(0f, 0.03f, 0.15f), new Vector3(16f, 0.16f, 6.5f), wallInset);
            Cube("Title Front Rail", new Vector3(0f, -0.06f, -3.3f), new Vector3(16.2f, 0.18f, 0.22f), trim);

            // Framing columns at the edges of the vignette.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side > 0 ? 7.6f : 0.2f;
                Cylinder("Title Column", new Vector3(x, 3.1f, 2.9f), 0.62f, 6.2f, trim);
                Cube("Title Column Base", new Vector3(x, 0.15f, 2.9f), new Vector3(1.08f, 0.3f, 1.08f), line);
                Cube("Title Column Cap", new Vector3(x, 6.2f, 2.9f), new Vector3(1.08f, 0.3f, 1.08f), line);
            }

            const float fx = 3.6f;

            // Raised dais with a glowing rim under the hero.
            Cylinder("Title Dais", new Vector3(fx, 0.12f, 0.55f), 3.4f, 0.5f, wallInset);
            Cylinder("Title Dais Trim", new Vector3(fx, 0.36f, 0.55f), 3.5f, 0.1f, trim);
            Material daisGlow = Mat("#E8B45C", 0.2f, 0.4f, "#FFD36A", 0.7f);
            Cylinder("Title Dais Glow", new Vector3(fx, 0.42f, 0.55f), 3.0f, 0.06f, daisGlow);

            // Halo and soft glow behind the hero.
            AddSpriteBillboard("glow_blob", new Vector3(fx, 2.2f, 1.3f), 7.5f, 89, new Color(1f, 0.85f, 0.5f, 0.32f), 0f, PropMotion.Pulse, 0.5f, 0.05f);
            AddSpriteBillboard("resonance_ring", new Vector3(fx, 2.1f, 1.1f), 4.6f, 90, new Color(1f, 0.82f, 0.45f, 0.5f), 0f, PropMotion.Pulse, 0.8f, 0.06f);

            // The great clock behind the hero, hands slowly turning.
            Transform clock = Empty("Title Great Clock", new Vector3(fx, 3.6f, 3.95f));
            for (int i = 0; i < 24; i++)
            {
                float angle = i * 15f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 3.0f, Mathf.Sin(rad) * 3.0f, 0f);
                Cube("Clock Segment", pos, new Vector3(0.56f, 0.13f, 0.16f), i % 3 == 0 ? glow : brass, Quaternion.Euler(0f, 0f, angle + 90f), clock);
            }
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 2.35f, Mathf.Sin(rad) * 2.35f, -0.05f);
                Cube("Clock Tick", pos, new Vector3(0.24f, 0.08f, 0.12f), gold, Quaternion.Euler(0f, 0f, angle + 90f), clock);
            }
            Sphere("Clock Hub", new Vector3(0f, 0f, -0.12f), Vector3.one * 0.48f, gold, clock);
            Transform minuteHand = Empty("Clock Minute Hand", Vector3.zero, clock);
            Cube("Minute Hand", new Vector3(0f, 1.1f, -0.16f), new Vector3(0.14f, 2.2f, 0.1f), gold, Quaternion.identity, minuteHand);
            AnimatedProp minuteSpin = minuteHand.gameObject.AddComponent<AnimatedProp>();
            minuteSpin.Motion = PropMotion.SpinZ;
            minuteSpin.Speed = -0.02f;
            Transform hourHand = Empty("Clock Hour Hand", Vector3.zero, clock);
            Cube("Hour Hand", new Vector3(0f, 0.75f, -0.2f), new Vector3(0.2f, 1.5f, 0.1f), copper, Quaternion.Euler(0f, 0f, 120f), hourHand);
            AnimatedProp hourSpin = hourHand.gameObject.AddComponent<AnimatedProp>();
            hourSpin.Motion = PropMotion.SpinZ;
            hourSpin.Speed = -0.004f;

            // Bell above the clock, swaying gently.
            Transform bell = Empty("Title Bell", new Vector3(fx, 6.2f, 3.4f));
            Sphere("Bell Crown", new Vector3(0f, 0.4f, 0f), new Vector3(1.7f, 1.45f, 0.9f), brass, bell);
            Cylinder("Bell Mouth", new Vector3(0f, -0.4f, 0f), 2.1f, 0.28f, copper, Quaternion.identity, bell);
            Sphere("Bell Clapper", new Vector3(0f, -1.0f, 0f), Vector3.one * 0.42f, gold, bell);
            Cube("Bell Crack", new Vector3(0.5f, 0.15f, -0.42f), new Vector3(0.07f, 0.9f, 0.04f), crimson, Quaternion.Euler(0f, 0f, -16f), bell);
            AnimatedProp bellSway = bell.gameObject.AddComponent<AnimatedProp>();
            bellSway.Motion = PropMotion.Pendulum;
            bellSway.Speed = 0.5f;
            bellSway.Amplitude = 3f;

            // Foreground pendulum for depth and motion.
            Transform pendulum = Empty("Title Pendulum", new Vector3(0.7f, 6.5f, 1.2f));
            Cylinder("Pendulum Rod", new Vector3(0f, -2.2f, 0f), 0.2f, 4.5f, brass, Quaternion.identity, pendulum);
            Sphere("Pendulum Bob", new Vector3(0f, -4.45f, 0f), new Vector3(1.15f, 1.15f, 0.42f), copper, pendulum);
            Sphere("Pendulum Lens", new Vector3(0f, -4.45f, -0.24f), new Vector3(0.45f, 0.45f, 0.18f), glow, pendulum);
            AnimatedProp swing = pendulum.gameObject.AddComponent<AnimatedProp>();
            swing.Motion = PropMotion.Pendulum;
            swing.Speed = 0.85f;
            swing.Amplitude = 8f;

            // A fan of memory cards orbiting the hero: the card-roguelike signature.
            Vector3[] cardPos =
            {
                new Vector3(1.5f, 2.6f, 0.9f),
                new Vector3(2.2f, 3.5f, 0.8f),
                new Vector3(3.3f, 3.9f, 0.7f),
                new Vector3(4.5f, 3.6f, 0.8f),
                new Vector3(5.3f, 2.7f, 0.9f)
            };
            float[] cardTilt = { -18f, -8f, 0f, 10f, 20f };
            Color[] cardTint =
            {
                Color.white,
                new Color(1f, 0.78f, 0.82f, 1f),
                new Color(0.82f, 1f, 0.95f, 1f),
                new Color(1f, 0.9f, 0.7f, 1f),
                Color.white
            };
            for (int i = 0; i < cardPos.Length; i++)
            {
                AddSpriteBillboard("card_back", cardPos[i], 1.5f, 110, cardTint[i], cardTilt[i], PropMotion.Bob, 0.6f + i * 0.07f, 0.16f);
            }

            // Slanted moonlight shafts across the vignette.
            AddShaft(new Vector3(5.4f, 5.2f, 2.2f), 2.2f, 7.5f, 18f, new Color(1f, 0.9f, 0.66f, 0.10f));
            AddShaft(new Vector3(2.6f, 5.4f, 2.4f), 1.6f, 7.0f, 14f, new Color(0.8f, 0.9f, 1f, 0.07f));

            // Glowing side windows.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side > 0 ? 6.4f : 1.4f;
                for (int row = 0; row < 2; row++)
                {
                    float y = 2.0f + row * 1.9f;
                    Cube("Window", new Vector3(x, y, 4.18f), new Vector3(0.72f, 1.05f, 0.12f), blue);
                    Sphere("Window Light", new Vector3(x, y, 4.04f), new Vector3(0.28f, 0.56f, 0.08f), gold);
                }
            }

            // Drifting motes.
            for (int i = 0; i < 14; i++)
            {
                float x = 0.6f + (i * 1.37f) % 6.6f;
                float y = 1.0f + (i * 0.91f) % 4.8f;
                float z = 0.4f + (i * 0.53f) % 2.2f;
                GameObject mote = Sphere("Title Mote", new Vector3(x, y, z), Vector3.one * (0.06f + (i % 2) * 0.02f), i % 3 == 0 ? glow : gold);
                AnimatedProp prop = mote.AddComponent<AnimatedProp>();
                prop.Motion = PropMotion.Mote;
                prop.Speed = 0.6f + (i % 4) * 0.1f;
                prop.Amplitude = 0.34f;
            }

            AddLight("Title Key Light", new Vector3(-1.5f, 5.4f, -4.0f), "#E7D9BC", 1.15f, 17f);
            AddLight("Title Fill Light", new Vector3(6.5f, 1.6f, -3.6f), "#6F92C4", 0.5f, 12f);
            AddLight("Title Rim Light", new Vector3(7.2f, 3.4f, 1.6f), "#4B91A0", 0.9f, 9f);
            AddLight("Title Bell Core", new Vector3(fx, 4.6f, 2.2f), "#FFD36A", 1.4f, 8f, true);
            AddLight("Title Dais Glow", new Vector3(fx, 0.9f, 0.2f), "#FFC96A", 0.8f, 6f, true);
            return _root;
        }

        public void Dispose()
        {
            if (_root != null)
            {
                Object.Destroy(_root.gameObject);
                _root = null;
            }
            for (int i = 0; i < _materials.Count; i++)
            {
                Object.Destroy(_materials[i]);
            }
            _materials.Clear();
            for (int i = 0; i < _runtimeSprites.Count; i++)
            {
                Object.Destroy(_runtimeSprites[i]);
            }
            _runtimeSprites.Clear();
        }

        private static Color Hex(string hex)
        {
            Color color;
            return ColorUtility.TryParseHtmlString(hex, out color) ? color : Color.magenta;
        }

        private Material Mat(string hex, float metallic = 0.12f, float smoothness = 0.25f, string emissionHex = null, float emissionStrength = 0f)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }
            Material material = new Material(shader);
            Color color = Hex(hex);
            material.color = color;
            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", metallic);
            }
            if (material.HasProperty("_Glossiness"))
            {
                material.SetFloat("_Glossiness", smoothness);
            }
            if (!string.IsNullOrEmpty(emissionHex) && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Hex(emissionHex) * Mathf.Max(0f, emissionStrength));
            }
            _materials.Add(material);
            return material;
        }

        private static void StripCollider(GameObject gameObject)
        {
            Collider collider = gameObject.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }
        }

        private GameObject Cube(string name, Vector3 position, Vector3 size, Material material, Quaternion? rotation = null, Transform parent = null)
        {
            GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gameObject.name = name;
            StripCollider(gameObject);
            gameObject.transform.SetParent(parent != null ? parent : _root, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localRotation = rotation ?? Quaternion.identity;
            gameObject.transform.localScale = size;
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            return gameObject;
        }

        private GameObject Cylinder(string name, Vector3 position, float diameter, float height, Material material, Quaternion? rotation = null, Transform parent = null)
        {
            GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gameObject.name = name;
            StripCollider(gameObject);
            gameObject.transform.SetParent(parent != null ? parent : _root, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localRotation = rotation ?? Quaternion.identity;
            gameObject.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            return gameObject;
        }

        private GameObject Sphere(string name, Vector3 position, Vector3 size, Material material, Transform parent = null)
        {
            GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            gameObject.name = name;
            StripCollider(gameObject);
            gameObject.transform.SetParent(parent != null ? parent : _root, false);
            gameObject.transform.localPosition = position;
            gameObject.transform.localScale = size;
            gameObject.GetComponent<Renderer>().sharedMaterial = material;
            return gameObject;
        }

        private Transform Empty(string name, Vector3 position, Transform parent = null)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent != null ? parent : _root, false);
            gameObject.transform.localPosition = position;
            return gameObject.transform;
        }

        private static AnimatedProp Animate(GameObject gameObject, PropMotion motion, float speed, float amplitude)
        {
            AnimatedProp prop = gameObject.AddComponent<AnimatedProp>();
            prop.Motion = motion;
            prop.Speed = speed;
            prop.Amplitude = amplitude;
            return prop;
        }

        private Light AddLight(string name, Vector3 position, string colorHex, float intensity, float range, bool flicker = false)
        {
            GameObject lightObject = new GameObject(name);
            lightObject.transform.SetParent(_root, false);
            lightObject.transform.localPosition = position;
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Hex(colorHex);
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            if (flicker)
            {
                AnimatedProp prop = lightObject.AddComponent<AnimatedProp>();
                prop.Motion = PropMotion.FlickerLight;
                prop.Speed = 7.5f;
                prop.Amplitude = 0.18f;
            }
            return light;
        }

        private static string BackdropKey(RegionId region)
        {
            switch (region)
            {
                case RegionId.Archive: return "archive";
                case RegionId.Garden: return "garden";
                case RegionId.Forge: return "forge";
                default: return "belfry";
            }
        }

        private void AddBackdrop(string key, float z)
        {
            Texture2D tex = Resources.Load<Texture2D>("Art/backdrop_" + key);
            if (tex == null)
            {
                return;
            }
            tex.filterMode = FilterMode.Point;
            GameObject go = new GameObject("Backdrop_" + key);
            go.transform.SetParent(_root, false);
            go.transform.localPosition = new Vector3(0f, 3.2f, z);

            const float w = 22f;
            const float h = 9.6f;
            Mesh mesh = new Mesh();
            mesh.vertices = new[]
            {
                new Vector3(-w * 0.5f, -h * 0.5f, 0f),
                new Vector3(w * 0.5f, -h * 0.5f, 0f),
                new Vector3(w * 0.5f, h * 0.5f, 0f),
                new Vector3(-w * 0.5f, h * 0.5f, 0f)
            };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            // Double-sided so the painted backdrop is visible regardless of winding.
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            mesh.normals = new[] { -Vector3.forward, -Vector3.forward, -Vector3.forward, -Vector3.forward };
            go.AddComponent<MeshFilter>().mesh = mesh;

            Material mat = new Material(Shader.Find("Unlit/Texture"));
            mat.mainTexture = tex;
            go.AddComponent<MeshRenderer>().material = mat;
            _materials.Add(mat);
        }

        private GameObject AddSpriteBillboard(
            string key,
            Vector3 position,
            float scale,
            int sortingOrder,
            Color color,
            float tiltZ,
            PropMotion motion,
            float speed,
            float amplitude)
        {
            Texture2D tex = Resources.Load<Texture2D>("Art/" + key);
            if (tex == null)
            {
                return null;
            }
            tex.filterMode = FilterMode.Point;
            GameObject go = new GameObject("TitleSprite_" + key);
            go.transform.SetParent(_root, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(7.3f, 0f, tiltZ);
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                64f,
                0,
                SpriteMeshType.FullRect);
            _runtimeSprites.Add(sprite);
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            renderer.color = color;
            if (amplitude > 0f)
            {
                AnimatedProp prop = go.AddComponent<AnimatedProp>();
                prop.Motion = motion;
                prop.Speed = speed;
                prop.Amplitude = amplitude;
            }
            return go;
        }

        private void AddShaft(Vector3 position, float width, float height, float tiltZ, Color color)
        {
            Texture2D tex = Resources.Load<Texture2D>("Art/glow_blob");
            if (tex == null)
            {
                return;
            }
            tex.filterMode = FilterMode.Point;
            GameObject go = new GameObject("TitleLightShaft");
            go.transform.SetParent(_root, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(7.3f, 0f, tiltZ);
            Mesh mesh = new Mesh();
            mesh.vertices = new[]
            {
                new Vector3(-width * 0.5f, -height * 0.5f, 0f),
                new Vector3(width * 0.5f, -height * 0.5f, 0f),
                new Vector3(width * 0.5f, height * 0.5f, 0f),
                new Vector3(-width * 0.5f, height * 0.5f, 0f)
            };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 1, 2, 0, 2, 3 };
            mesh.normals = new[] { -Vector3.forward, -Vector3.forward, -Vector3.forward, -Vector3.forward };
            go.AddComponent<MeshFilter>().mesh = mesh;
            Material mat = new Material(Shader.Find("Sprites/Default"));
            mat.mainTexture = tex;
            mat.color = color;
            go.AddComponent<MeshRenderer>().material = mat;
            _materials.Add(mat);
        }

        private void ApplyAtmosphere(RegionId region)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Trilight;

            switch (region)
            {
                case RegionId.Archive:
                    RenderSettings.fogColor = Hex("#08142E");
                    RenderSettings.fogDensity = 0.021f;
                    RenderSettings.ambientSkyColor = Hex("#526B96") * 0.85f;
                    RenderSettings.ambientEquatorColor = Hex("#26395C") * 0.78f;
                    RenderSettings.ambientGroundColor = Hex("#0A1328") * 0.72f;
                    break;

                case RegionId.Garden:
                    RenderSettings.fogColor = Hex("#071D24");
                    RenderSettings.fogDensity = 0.024f;
                    RenderSettings.ambientSkyColor = Hex("#5A9382") * 0.82f;
                    RenderSettings.ambientEquatorColor = Hex("#254C4D") * 0.78f;
                    RenderSettings.ambientGroundColor = Hex("#07161C") * 0.72f;
                    break;

                case RegionId.Forge:
                    RenderSettings.fogColor = Hex("#1B0B17");
                    RenderSettings.fogDensity = 0.022f;
                    RenderSettings.ambientSkyColor = Hex("#8A463A") * 0.8f;
                    RenderSettings.ambientEquatorColor = Hex("#4A1F31") * 0.75f;
                    RenderSettings.ambientGroundColor = Hex("#130914") * 0.72f;
                    break;

                default:
                    RenderSettings.fogColor = Hex("#07132D");
                    RenderSettings.fogDensity = 0.019f;
                    RenderSettings.ambientSkyColor = Hex("#5576A3") * 0.84f;
                    RenderSettings.ambientEquatorColor = Hex("#343C67") * 0.78f;
                    RenderSettings.ambientGroundColor = Hex("#091126") * 0.72f;
                    break;
            }
        }

        private void BuildCommonStage(RegionId region)
        {
            string bg;
            string floor;
            string wall;
            string trim;
            string edge;
            string glow;
            switch (region)
            {
                case RegionId.Archive:
                    bg = "#0B1A3C"; floor = "#16294D"; wall = "#091630"; trim = "#B96C43"; edge = "#D8CBAF"; glow = "#F0D9A0";
                    break;
                case RegionId.Garden:
                    bg = "#0B2C31"; floor = "#183E3D"; wall = "#082B31"; trim = "#B96C43"; edge = "#4C8A73"; glow = "#8BD8C7";
                    break;
                case RegionId.Forge:
                    bg = "#35131F"; floor = "#391A27"; wall = "#1B0E20"; trim = "#C16E3F"; edge = "#8F2F45"; glow = "#FF7A3C";
                    break;
                default:
                    bg = "#10234A"; floor = "#182D53"; wall = "#0A1838"; trim = "#C98A48"; edge = "#EDB85A"; glow = "#FFE293";
                    break;
            }

            Material wallMat = Mat(wall, 0.08f, 0.18f);
            Material floorMat = Mat(floor, 0.16f, 0.22f);
            Material trimMat = Mat(trim, 0.55f, 0.46f);
            Material edgeMat = Mat(edge, 0.22f, 0.3f, edge, 0.18f);
            Material glowMat = Mat(glow, 0.05f, 0.32f, glow, 1.45f);

            Cube("Back Wall", new Vector3(0f, 3.2f, 4.8f), new Vector3(22f, 9.4f, 0.45f), wallMat);
            AddBackdrop(BackdropKey(region), 4.5f);
            Cube("Floor", new Vector3(0f, -0.32f, 0f), new Vector3(17f, 0.62f, 8f), floorMat);
            Cube("Stage Lip", new Vector3(0f, 0.03f, 0.15f), new Vector3(15.8f, 0.16f, 6.6f), Mat(bg, 0.12f, 0.28f));
            Cube("Front Rail", new Vector3(0f, -0.06f, -3.35f), new Vector3(16.2f, 0.22f, 0.25f), trimMat);
            Cube("Back Trim", new Vector3(0f, 6.45f, 3.7f), new Vector3(16.2f, 0.2f, 0.42f), trimMat);

            for (int i = -6; i <= 6; i++)
            {
                Cube(
                    "Floor Fold " + i,
                    new Vector3(i * 1.18f, 0.12f, 0.15f),
                    new Vector3(0.055f, 0.035f, 6.1f),
                    edgeMat);
            }

            for (int i = -3; i <= 3; i++)
            {
                Cube(
                    "Back Fold " + i,
                    new Vector3(i * 2.35f, 3.2f, 4.54f),
                    new Vector3(0.055f, 6.1f, 0.06f),
                    edgeMat);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 7.45f;
                Cylinder("Column", new Vector3(x, 3.1f, 2.9f), 0.68f, 6.2f, trimMat);
                Cube("Column Base", new Vector3(x, 0.15f, 2.9f), new Vector3(1.15f, 0.34f, 1.15f), edgeMat);
                Cube("Column Cap", new Vector3(x, 6.2f, 2.9f), new Vector3(1.15f, 0.34f, 1.15f), edgeMat);
                Sphere("Column Lamp", new Vector3(x, 5.5f, 2.25f), Vector3.one * 0.34f, glowMat);
            }

            AddLight("Stage Key", new Vector3(-3f, 5.4f, -4.5f), "#FFD9A3", 1.25f, 18f);
            AddLight("Stage Fill", new Vector3(4.6f, 2.1f, -3.6f), "#7FA3D8", 0.5f, 14f);
            AddLight("Stage Rim", new Vector3(5f, 3.2f, 1.5f), glow, 1.2f, 9f, true);
        }

        private void BuildArchive()
        {
            Material wood = Mat("#6B3D31", 0.25f, 0.32f);
            Material woodDark = Mat("#301C2E", 0.18f, 0.24f);
            Material bone = Mat("#D8CBAF", 0.08f, 0.2f);
            Material paperGlow = Mat("#E7D7B0", 0.05f, 0.32f, "#D8C18A", 0.52f);
            Material ink = Mat("#0D2148", 0.18f, 0.4f, "#1E5B66", 0.25f);
            Material bookBone = Mat("#858273", 0.1f, 0.2f);
            Material bookBlue = Mat("#274861", 0.16f, 0.28f);
            Material bookRed = Mat("#633142", 0.18f, 0.28f);
            Material bookCopper = Mat("#74503B", 0.2f, 0.26f);

            float[] shelfX = { -6.05f, -4.15f, -2.25f, 2.25f, 4.15f, 6.05f };
            for (int s = 0; s < shelfX.Length; s++)
            {
                float x = shelfX[s];
                Cube("Shelf Side L", new Vector3(x - 0.78f, 3f, 4.15f), new Vector3(0.16f, 5.2f, 0.62f), woodDark);
                Cube("Shelf Side R", new Vector3(x + 0.78f, 3f, 4.15f), new Vector3(0.16f, 5.2f, 0.62f), woodDark);
                for (int row = 0; row < 6; row++)
                {
                    float y = 0.75f + row * 0.86f;
                    Cube("Shelf Board", new Vector3(x, y - 0.13f, 4.12f), new Vector3(1.68f, 0.12f, 0.62f), wood);
                    for (int book = 0; book < 5; book++)
                    {
                        if ((row * 3 + book + s) % 6 == 0)
                        {
                            continue;
                        }
                        int variant = (book + row + s) % 4;
                        Material bookMat = variant == 0 ? bookBone : variant == 1 ? bookBlue : variant == 2 ? bookRed : bookCopper;
                        float height = 0.48f + ((book * 5 + row * 3 + s) % 3) * 0.07f;
                        Cube(
                            "Memory Book",
                            new Vector3(x - 0.58f + book * 0.29f, y + height * 0.5f, 3.98f),
                            new Vector3(0.2f, height, 0.36f),
                            bookMat);
                    }
                }
            }

            // Central catalogue niche.
            Cube("Niche", new Vector3(0f, 3.35f, 4.22f), new Vector3(3.2f, 4.8f, 0.34f), woodDark);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                Cylinder("Niche Column", new Vector3(dir * 1.25f, 3.35f, 3.92f), 0.28f, 4.7f, bone);
                Cube("Niche Capital", new Vector3(dir * 1.25f, 5.45f, 3.88f), new Vector3(0.62f, 0.24f, 0.48f), wood);
            }
            Sphere("Catalogue Eye", new Vector3(0f, 3.75f, 3.72f), new Vector3(1.25f, 1.25f, 0.28f), bone);
            Sphere("Catalogue Pupil", new Vector3(0f, 3.75f, 3.54f), new Vector3(0.48f, 0.72f, 0.2f), ink);

            Vector3[] pagePositions =
            {
                new Vector3(-5.6f, 4.6f, 2.4f),
                new Vector3(-3.4f, 5.3f, 2.8f),
                new Vector3(-0.9f, 4.9f, 2.2f),
                new Vector3(1.2f, 5.6f, 3.0f),
                new Vector3(4.8f, 4.65f, 2.55f)
            };
            for (int i = 0; i < pagePositions.Length; i++)
            {
                GameObject page = Cube(
                    "Floating Page",
                    pagePositions[i],
                    new Vector3(0.36f + (i % 2) * 0.1f, 0.48f, 0.035f),
                    paperGlow,
                    Quaternion.Euler(8f * (i % 3 - 1), 18f * (i % 4 - 1), 12f * (i % 3 - 1)));
                Animate(page, PropMotion.Bob, 0.75f + i * 0.08f, 0.18f + (i % 3) * 0.06f);
            }

            Cylinder("Ink Pool A", new Vector3(-3.2f, 0.15f, -1.3f), 2.1f, 0.045f, ink);
            Cylinder("Ink Pool B", new Vector3(3.8f, 0.15f, -0.7f), 1.55f, 0.045f, ink);
            Cylinder("Ink Pool C", new Vector3(0.8f, 0.15f, -2.2f), 1.1f, 0.045f, ink);

            for (int i = 0; i < 10; i++)
            {
                float x = -6.2f + (i * 3.17f) % 12.4f;
                float y = 1.2f + (i * 1.91f) % 4.4f;
                float z = 0.5f + (i * 0.83f) % 2.6f;
                GameObject mote = Sphere("Paper Mote", new Vector3(x, y, z), Vector3.one * (0.07f + (i % 2) * 0.025f), paperGlow);
                AnimatedProp prop = mote.AddComponent<AnimatedProp>();
                prop.Motion = PropMotion.Mote;
                prop.Speed = 0.55f + (i % 4) * 0.08f;
                prop.Amplitude = 0.36f + (i % 3) * 0.11f;
            }
        }

        private void BuildGarden()
        {
            Material verdigris = Mat("#3E7569", 0.34f, 0.38f);
            Material moss = Mat("#285B4F", 0.12f, 0.25f);
            Material copper = Mat("#B96C43", 0.6f, 0.5f);
            Material water = Mat("#1B6167", 0.3f, 0.68f, "#2D9B91", 0.3f);
            Material glow = Mat("#A6F2CF", 0.05f, 0.3f, "#8BD8C7", 1.35f);
            Material pollen = Mat("#F0BD58", 0.05f, 0.28f, "#FFE293", 1.45f);
            Material red = Mat("#B74258", 0.15f, 0.32f, "#CF4D55", 0.35f);
            Material stone = Mat("#49665F", 0.18f, 0.2f);

            Cube("Still Water", new Vector3(0f, 0.14f, -0.3f), new Vector3(15.4f, 0.055f, 5.8f), water);
            for (int i = 0; i < 7; i++)
            {
                float x = -5.8f + i * 1.93f;
                float z = 2.55f + (i % 2) * 0.5f;
                Cylinder("Ruined Pillar", new Vector3(x, 2.7f, z), 0.62f, 5.2f + (i % 3) * 0.35f, stone);
                Cube("Pillar Cap", new Vector3(x, 5.35f + (i % 3) * 0.175f, z), new Vector3(1.05f, 0.3f, 1.05f), verdigris);
            }

            // Circular drowned seal.
            Transform seal = Empty("Drowned Seal", new Vector3(0f, 3.45f, 4.15f));
            for (int i = 0; i < 20; i++)
            {
                float angle = i * 18f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 2.65f, Mathf.Sin(rad) * 2.65f, 0f);
                Cube("Seal Segment", pos, new Vector3(0.75f, 0.1f, 0.16f), i % 5 == 0 ? pollen : copper, Quaternion.Euler(0f, 0f, angle), seal);
            }
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 1.9f, Mathf.Sin(rad) * 1.9f, 0.04f);
                Cube("Seal Tick", pos, new Vector3(0.24f, 0.08f, 0.1f), glow, Quaternion.Euler(0f, 0f, angle), seal);
            }
            Sphere("Seal Core", new Vector3(0f, 0f, 0.08f), new Vector3(1.0f, 1.0f, 0.22f), red, seal);

            // Hanging roots and vines.
            for (int i = 0; i < 12; i++)
            {
                float x = -6.5f + i * 1.18f;
                float length = 1.35f + (i * 5 % 4) * 0.48f;
                float top = 5.95f - (i % 3) * 0.16f;
                Cylinder("Hanging Root", new Vector3(x, top - length * 0.5f, 3.45f - (i % 2) * 0.35f), 0.12f, length, i % 3 == 0 ? moss : verdigris);
                Sphere("Root Knot", new Vector3(x + 0.08f, top - length, 3.35f), new Vector3(0.28f, 0.34f, 0.24f), moss);
            }

            Vector3[] lilies =
            {
                new Vector3(-4.8f, 0.24f, -0.9f),
                new Vector3(-2.4f, 0.24f, 0.6f),
                new Vector3(1.8f, 0.24f, -1.4f),
                new Vector3(4.6f, 0.24f, 0.4f),
                new Vector3(5.7f, 0.24f, -1.8f)
            };
            for (int i = 0; i < lilies.Length; i++)
            {
                Cylinder("Lily", lilies[i], 1.15f - (i % 2) * 0.22f, 0.08f, moss);
                Sphere("Lily Heart", lilies[i] + Vector3.up * 0.13f, Vector3.one * 0.32f, i % 2 == 0 ? red : pollen);
            }

            for (int i = 0; i < 12; i++)
            {
                float x = -6.2f + (i * 2.93f) % 12.4f;
                float y = 1.0f + (i * 1.37f) % 4.7f;
                float z = 0.4f + (i * 0.71f) % 2.6f;
                GameObject mote = Sphere("Pollen Mote", new Vector3(x, y, z), Vector3.one * (0.07f + (i % 2) * 0.024f), i % 4 == 0 ? glow : pollen);
                AnimatedProp prop = mote.AddComponent<AnimatedProp>();
                prop.Motion = PropMotion.Mote;
                prop.Speed = 0.55f + (i % 4) * 0.09f;
                prop.Amplitude = 0.4f + (i % 3) * 0.15f;
            }

            AddLight("Water Glow", new Vector3(0f, 1.1f, -0.2f), "#67D9C0", 1.5f, 9f, true);
            AddLight("Pollen Side", new Vector3(4.8f, 4.1f, 2f), "#FFE07A", 1.25f, 7f, true);
        }

        private void BuildForge()
        {
            Material iron = Mat("#252036", 0.48f, 0.38f);
            Material slag = Mat("#431B2D", 0.3f, 0.25f);
            Material copper = Mat("#C16E3F", 0.68f, 0.52f);
            Material brass = Mat("#E0A54D", 0.62f, 0.48f, "#F0BD58", 0.2f);
            Material lava = Mat("#9A2F31", 0.1f, 0.3f, "#FF6A32", 2.2f);
            Material core = Mat("#F0BD58", 0.08f, 0.35f, "#FFE293", 2.8f);
            Material smoke = Mat("#5D3A49", 0.05f, 0.2f);

            // Furnace mouth and banked fire.
            Cube("Furnace Backing", new Vector3(0f, 3.45f, 4.25f), new Vector3(4.5f, 4.8f, 0.42f), iron);
            Cube("Furnace Top", new Vector3(0f, 5.75f, 3.92f), new Vector3(5.2f, 0.55f, 0.75f), copper);
            Cube("Furnace Sill", new Vector3(0f, 1.05f, 3.92f), new Vector3(5.2f, 0.55f, 0.75f), copper);
            for (int dir = -1; dir <= 1; dir += 2)
            {
                Cube("Furnace Side", new Vector3(dir * 2.32f, 3.4f, 3.92f), new Vector3(0.58f, 4.2f, 0.75f), copper);
            }
            Sphere("Furnace Fire", new Vector3(0f, 3.2f, 3.75f), new Vector3(2.6f, 2.9f, 0.32f), lava);
            Sphere("Furnace Core", new Vector3(0f, 3.05f, 3.55f), new Vector3(1.15f, 1.65f, 0.24f), core);

            // Interlocking wall gears.
            CreateGear("Upper Left Gear", new Vector3(-4.6f, 4.45f, 3.75f), 2.5f, 8, copper, iron, 0.45f);
            CreateGear("Center Right Gear", new Vector3(3.85f, 4.25f, 3.76f), 2.1f, 10, brass, copper, -0.55f);
            CreateGear("Lower Left Gear", new Vector3(-3.25f, 2.15f, 3.72f), 1.35f, 8, copper, iron, -0.72f);
            CreateGear("Lower Right Gear", new Vector3(5.25f, 2.35f, 3.72f), 1.55f, 8, iron, copper, 0.62f);

            // Pipes and chains.
            Cylinder("Pipe Upper", new Vector3(0f, 6.04f, 2.7f), 0.3f, 14f, iron, Quaternion.Euler(0f, 0f, 90f));
            Cylinder("Pipe Left", new Vector3(-6.5f, 3.2f, 3.3f), 0.24f, 5.6f, copper);
            Cylinder("Pipe Right", new Vector3(6.5f, 3.2f, 3.3f), 0.24f, 5.6f, copper);
            for (int i = 0; i < 6; i++)
            {
                float x = -5.6f + i * 2.24f;
                Cylinder("Hanging Chain", new Vector3(x, 4.9f - (i % 2) * 0.5f, 2.35f), 0.09f, 2.0f + (i % 2) * 0.75f, iron);
            }

            // Floor lava cracks.
            float[] crackX = { -5.1f, -2.6f, 0.6f, 3.0f, 5.45f };
            for (int i = 0; i < crackX.Length; i++)
            {
                Cube("Lava Crack", new Vector3(crackX[i], 0.16f, -0.35f - (i % 2) * 0.5f), new Vector3(0.16f, 0.055f, 4.5f - (i % 3) * 0.55f), lava);
            }

            for (int i = 0; i < 9; i++)
            {
                float x = -5.8f + (i * 2.53f) % 11.6f;
                float z = -1.4f + (i * 0.91f) % 3.1f;
                GameObject ember = Sphere("Ember", new Vector3(x, 0.42f, z), Vector3.one * (0.065f + (i % 2) * 0.025f), core);
                AnimatedProp prop = ember.AddComponent<AnimatedProp>();
                prop.Motion = PropMotion.Mote;
                prop.Speed = 0.9f + (i % 4) * 0.16f;
                prop.Amplitude = 0.45f;
            }

            Sphere("Chimney Smoke A", new Vector3(-2.7f, 6.35f, 3.4f), new Vector3(1.1f, 0.62f, 0.8f), smoke);
            Sphere("Chimney Smoke B", new Vector3(4.15f, 6.2f, 3.3f), new Vector3(1.35f, 0.72f, 0.8f), smoke);

            AddLight("Furnace Glow", new Vector3(0f, 3.2f, 2.2f), "#FF7A3C", 2.25f, 11f, true);
            AddLight("Forge Side", new Vector3(-5.5f, 4.2f, 0.5f), "#E49A4C", 1.15f, 8f, true);
        }

        private void CreateGear(string name, Vector3 position, float diameter, int teeth, Material main, Material inset, float speed)
        {
            Transform gear = Empty(name, position);
            Cylinder("Gear Body", Vector3.zero, diameter, 0.24f, main, Quaternion.Euler(90f, 0f, 0f), gear);
            Cylinder("Gear Hub", new Vector3(0f, 0f, -0.16f), diameter * 0.42f, 0.12f, inset, Quaternion.Euler(90f, 0f, 0f), gear);
            Cylinder("Gear Pin", new Vector3(0f, 0f, -0.25f), diameter * 0.16f, 0.16f, main, Quaternion.Euler(90f, 0f, 0f), gear);
            float radius = diameter * 0.5f + 0.08f;
            for (int i = 0; i < teeth; i++)
            {
                float angle = i * (360f / teeth);
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius, 0f);
                Cube("Gear Tooth", pos, new Vector3(0.34f, 0.34f, 0.34f), main, Quaternion.Euler(0f, 0f, angle), gear);
            }
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 120f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * diameter * 0.25f, Mathf.Sin(rad) * diameter * 0.25f, -0.24f);
                Cube("Gear Spoke", pos, new Vector3(diameter * 0.32f, 0.1f, 0.08f), main, Quaternion.Euler(0f, 0f, angle), gear);
            }
            AnimatedProp prop = gear.gameObject.AddComponent<AnimatedProp>();
            prop.Motion = PropMotion.SpinZ;
            prop.Speed = speed;
        }

        private void BuildBelfry()
        {
            Material copper = Mat("#B87442", 0.62f, 0.5f);
            Material brass = Mat("#D89C4D", 0.66f, 0.5f, "#E6A954", 0.18f);
            Material gold = Mat("#EDB85A", 0.58f, 0.48f, "#FFE293", 0.32f);
            Material glow = Mat("#FFE293", 0.05f, 0.28f, "#FFE293", 1.65f);
            Material blue = Mat("#27476F", 0.28f, 0.38f);
            Material bone = Mat("#E4D4B4", 0.06f, 0.28f, "#E4D4B4", 0.45f);
            Material crimson = Mat("#8F2F45", 0.25f, 0.34f, "#CF4D55", 0.28f);

            // Clock circle on the rear wall.
            Transform clock = Empty("Great Clock", new Vector3(0f, 3.55f, 4.1f));
            for (int i = 0; i < 24; i++)
            {
                float angle = i * 15f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 3.15f, Mathf.Sin(rad) * 3.15f, 0f);
                Cube("Clock Segment", pos, new Vector3(0.58f, 0.13f, 0.16f), i % 3 == 0 ? glow : brass, Quaternion.Euler(0f, 0f, angle + 90f), clock);
            }
            for (int i = 0; i < 12; i++)
            {
                float angle = i * 30f;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Cos(rad) * 2.48f, Mathf.Sin(rad) * 2.48f, -0.05f);
                Cube("Clock Tick", pos, new Vector3(0.24f, 0.08f, 0.12f), gold, Quaternion.Euler(0f, 0f, angle + 90f), clock);
            }
            Sphere("Clock Hub", new Vector3(0f, 0f, -0.12f), Vector3.one * 0.48f, gold, clock);

            // Bell suspended in front of the clock.
            Transform bell = Empty("Resonance Bell", new Vector3(0f, 4.6f, 3.62f));
            Sphere("Bell Crown", new Vector3(0f, 0.55f, 0f), new Vector3(2.15f, 1.85f, 1.05f), brass, bell);
            Cylinder("Bell Mouth", new Vector3(0f, -0.55f, 0f), 2.65f, 0.34f, copper, Quaternion.identity, bell);
            Cylinder("Bell Clapper Rod", new Vector3(0f, -0.95f, 0f), 0.12f, 0.85f, copper, Quaternion.identity, bell);
            Sphere("Bell Clapper", new Vector3(0f, -1.45f, 0f), Vector3.one * 0.52f, gold, bell);
            Cube("Bell Crack", new Vector3(0.66f, 0.2f, -0.53f), new Vector3(0.08f, 1.15f, 0.04f), crimson, Quaternion.Euler(0f, 0f, -16f), bell);

            // The pendulum hangs in front of the stage and sways behind the combatants.
            Transform pendulum = Empty("Pendulum Pivot", new Vector3(0f, 6.15f, 2.7f));
            Cylinder("Pendulum Rod", new Vector3(0f, -2.2f, 0f), 0.2f, 4.5f, brass, Quaternion.identity, pendulum);
            Sphere("Pendulum Bob", new Vector3(0f, -4.45f, 0f), new Vector3(1.15f, 1.15f, 0.42f), copper, pendulum);
            Sphere("Pendulum Lens", new Vector3(0f, -4.45f, -0.24f), new Vector3(0.45f, 0.45f, 0.18f), glow, pendulum);
            AnimatedProp swing = pendulum.gameObject.AddComponent<AnimatedProp>();
            swing.Motion = PropMotion.Pendulum;
            swing.Speed = 1.05f;
            swing.Amplitude = 11f;

            // Floating memory plates.
            Vector3[] plates =
            {
                new Vector3(-5.7f, 4.65f, 2.2f),
                new Vector3(-3.9f, 5.35f, 2.75f),
                new Vector3(3.75f, 5.35f, 2.75f),
                new Vector3(5.7f, 4.45f, 2.15f),
                new Vector3(-2.55f, 2.25f, 0.9f),
                new Vector3(2.7f, 2.2f, 0.88f)
            };
            for (int i = 0; i < plates.Length; i++)
            {
                GameObject plate = Cube(
                    "Memory Plate",
                    plates[i],
                    new Vector3(0.48f, 0.68f, 0.04f),
                    i % 3 == 0 ? crimson : bone,
                    Quaternion.Euler(0f, (i % 2 == 0 ? -1f : 1f) * 18f, (i % 3 - 1) * 9f));
                AnimatedProp prop = plate.AddComponent<AnimatedProp>();
                prop.Motion = PropMotion.Bob;
                prop.Speed = 0.68f + i * 0.07f;
                prop.Amplitude = 0.22f;
            }

            // Tall side spires and glowing windows.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = 0; row < 3; row++)
                {
                    float y = 1.4f + row * 1.65f;
                    Cube("Window", new Vector3(side * 6.25f, y, 4.18f), new Vector3(0.72f, 1.05f, 0.12f), blue);
                    Sphere("Window Light", new Vector3(side * 6.25f, y, 4.04f), new Vector3(0.28f, 0.56f, 0.08f), glow);
                }
            }

            for (int i = 0; i < 10; i++)
            {
                float x = -6.2f + (i * 2.77f) % 12.4f;
                float y = 1.2f + (i * 1.41f) % 4.6f;
                float z = 0.5f + (i * 0.79f) % 2.5f;
                GameObject mote = Sphere("Bell Mote", new Vector3(x, y, z), Vector3.one * (0.068f + (i % 2) * 0.022f), i % 3 == 0 ? glow : gold);
                AnimatedProp prop = mote.AddComponent<AnimatedProp>();
                prop.Motion = PropMotion.Mote;
                prop.Speed = 0.6f + (i % 4) * 0.1f;
                prop.Amplitude = 0.38f;
            }

            AddLight("Belfry Warm Key", new Vector3(-3.6f, 5.2f, -2.6f), "#FFE0A0", 1.55f, 15f);
            AddLight("Belfry Blue Rim", new Vector3(5.1f, 3.6f, 1.4f), "#6C8FE0", 1.35f, 10f, true);
            AddLight("Bell Core", new Vector3(0f, 4.2f, 2.4f), "#FFD36A", 1.5f, 8f, true);
        }
    }
}
