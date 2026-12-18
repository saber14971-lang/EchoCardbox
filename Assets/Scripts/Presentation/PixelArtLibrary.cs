using System.Collections.Generic;
using UnityEngine;

namespace EchoCardbox.Presentation
{
    public sealed class PixelArtLibrary
    {
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();

        public PixelArtLibrary()
        {
            string[] keys =
            {
                "hero",
                "ink_crawler",
                "blank_haunt",
                "page_worm",
                "pollen_moth",
                "mirror_newt",
                "slag_gear",
                "ember_hound",
                "pendulum_acolyte",
                "archive_warden",
                "garden_warden",
                "forge_warden",
                "belfry_warden",
                "icon_attack",
                "icon_skill",
                "icon_power",
                "icon_exhaust",
                "icon_anchor",
                "icon_echo",
                "resonance_ring",
                "shadow_blob",
                "card_back",
                "glow_blob",
                "status_strength",
                "status_weak",
                "status_vulnerable",
                "status_block",
                "status_regen",
                "status_thorns",
                "ui_menu",
                "ui_deck",
                "ui_draw",
                "ui_discard",
                "ui_exhaust",
                "cardart_ink_blade",
                "cardart_bell_shield",
                "cardart_echo_slash",
                "cardart_dampen",
                "cardart_page_turn",
                "cardart_arc_blade",
                "cardart_copper_impact",
                "cardart_rebind_bell",
                "cardart_resonance_surge",
                "cardart_old_engraving",
                "cardart_memory_shard",
                "cardart_forgotten_tide",
                "cardart_tongue_strike",
                "cardart_warden_pin",
                "cardart_primordial_echo",
                "cardart_clockwork_heart",
                "cardart_silent_rewind",
                "cardart_clock_riposte",
                "cardart_cracked_echo",
                "cardart_suppression",
                "cardart_ink_chain",
                "cardart_pale_fog",
                "cardart_copper_battery",
                "cardart_ash_echo",
                "cardart_red_ink_cut",
                "cardart_forge_heart",
                "cardart_garden_bloom",
                "cardart_memory_knot",
                "cardart_bell_breaker"
            };

            for (int i = 0; i < keys.Length; i++)
            {
                Load(keys[i]);
            }
        }

        private void Load(string key)
        {
            Texture2D texture = Resources.Load<Texture2D>("Art/" + key);
            if (texture == null)
            {
                texture = CreateFallback(key);
            }
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.anisoLevel = 0;
            _textures[key] = texture;

            UnityEngine.Sprite sprite = UnityEngine.Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.08f),
                64f,
                0,
                SpriteMeshType.FullRect);
            sprite.name = key;
            _sprites[key] = sprite;
        }

        private static Texture2D CreateFallback(string key)
        {
            Texture2D texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[64];
            bool magenta = key.GetHashCode() % 2 == 0;
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % 8;
                int y = i / 8;
                bool checker = (x + y) % 2 == 0;
                pixels[i] = magenta
                    ? (checker ? new Color(0.95f, 0.2f, 0.55f, 1f) : new Color(0.1f, 0.5f, 0.55f, 1f))
                    : (checker ? new Color(0.95f, 0.65f, 0.25f, 1f) : new Color(0.1f, 0.15f, 0.3f, 1f));
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        public Texture2D Texture(string key)
        {
            Texture2D texture;
            if (_textures.TryGetValue(key, out texture))
            {
                return texture;
            }
            return _textures["icon_echo"];
        }

        public bool HasTexture(string key)
        {
            return _textures.ContainsKey(key);
        }

        public Sprite GetSprite(string key)
        {
            Sprite sprite;
            if (_sprites.TryGetValue(key, out sprite))
            {
                return sprite;
            }
            return _sprites["icon_echo"];
        }
    }
}
