using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Yahtzee.UI
{
    /// <summary>
    /// Vertical color ramp on a UI Graphic (top → bottom). Multiplies with Image.color.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Graphic))]
    public sealed class UiVerticalGradient : BaseMeshEffect
    {
        [SerializeField] private Color topColor = Color.white;
        [SerializeField] private Color bottomColor = Color.white;

        private static readonly List<UIVertex> Verts = new List<UIVertex>(64);

        public Color TopColor
        {
            get => topColor;
            set
            {
                topColor = value;
                if (graphic != null)
                    graphic.SetVerticesDirty();
            }
        }

        public Color BottomColor
        {
            get => bottomColor;
            set
            {
                bottomColor = value;
                if (graphic != null)
                    graphic.SetVerticesDirty();
            }
        }

        public void Configure(Color top, Color bottom)
        {
            topColor = top;
            bottomColor = bottom;
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0)
                return;

            Verts.Clear();
            vh.GetUIVertexStream(Verts);
            if (Verts.Count == 0)
                return;

            var minY = Verts[0].position.y;
            var maxY = minY;
            for (var i = 1; i < Verts.Count; i++)
            {
                var y = Verts[i].position.y;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }

            var range = maxY - minY;
            if (range < 0.0001f)
                range = 1f;

            for (var i = 0; i < Verts.Count; i++)
            {
                var v = Verts[i];
                var t = (v.position.y - minY) / range;
                var ramp = Color.Lerp(bottomColor, topColor, t);
                v.color *= ramp;
                Verts[i] = v;
            }

            vh.Clear();
            vh.AddUIVertexTriangleStream(Verts);
        }
    }
}
