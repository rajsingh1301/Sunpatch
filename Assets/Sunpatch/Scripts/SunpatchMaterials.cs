using System.Collections.Generic;
using UnityEngine;

namespace Sunpatch
{
    /// <summary>
    /// Shared unlit materials. "Sprites/Default" is in Unity's always-included shader list,
    /// so it survives Android builds without extra setup and supports transparency.
    /// </summary>
    public static class SunpatchMaterials
    {
        static readonly Dictionary<Color, Material> Cache = new Dictionary<Color, Material>();
        static Shader _shader;
        static Font _font;

        public static Material Solid(Color color)
        {
            if (Cache.TryGetValue(color, out var m) && m != null) return m;
            if (_shader == null) _shader = Shader.Find("Sprites/Default");
            m = new Material(_shader) { color = color };
            Cache[color] = m;
            return m;
        }

        public static Material Lines()
        {
            return Solid(Color.white);
        }

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static TextMesh MakeLabel(Transform parent, string name, float characterSize, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMesh>();
            text.font = Font;
            text.fontSize = 64;
            text.characterSize = characterSize;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            return text;
        }

        public static LineRenderer MakeLine(Transform parent, string name, float width, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = Lines();
            line.useWorldSpace = true;
            line.widthMultiplier = width;
            line.startColor = color;
            line.endColor = color;
            line.positionCount = 0;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }
}
