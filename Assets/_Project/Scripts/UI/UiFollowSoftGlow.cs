using UnityEngine;

namespace Yahtzee.UI
{
    /// <summary>
    /// Soft bloom that tracks a button by world corners so stretch-layout sizeDelta
    /// never collapses the glow back into the face (which reads as a clipped slab).
    /// Must live as a sibling (or outside masks), not as a child of the button.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class UiFollowSoftGlow : MonoBehaviour
    {
        [SerializeField] private RectTransform target;
        [SerializeField] private Vector2 sizePad = new Vector2(48f, 52f);
        [SerializeField] private Vector2 anchoredOffset = new Vector2(0f, -10f);

        private RectTransform _rect;
        private readonly Vector3[] _corners = new Vector3[4];

        public void Configure(RectTransform follow, Vector2 pad, Vector2 offset)
        {
            target = follow;
            sizePad = pad;
            anchoredOffset = offset;
            Sync();
        }

        private void OnEnable()
        {
            Sync();
        }

        private void LateUpdate()
        {
            Sync();
        }

        public void Sync()
        {
            if (target == null)
                return;

            if (_rect == null)
                _rect = transform as RectTransform;
            if (_rect == null)
                return;

            var parent = _rect.parent as RectTransform;
            if (parent == null)
                return;

            target.GetWorldCorners(_corners);
            var bl = parent.InverseTransformPoint(_corners[0]);
            var tl = parent.InverseTransformPoint(_corners[1]);
            var tr = parent.InverseTransformPoint(_corners[2]);

            var width = tr.x - bl.x;
            var height = tl.y - bl.y;
            if (width < 1f || height < 1f)
                return;

            var cx = (bl.x + tr.x) * 0.5f + anchoredOffset.x;
            var cy = (bl.y + tl.y) * 0.5f + anchoredOffset.y;

            _rect.anchorMin = new Vector2(0.5f, 0.5f);
            _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.localRotation = Quaternion.identity;
            _rect.localScale = Vector3.one;
            _rect.sizeDelta = new Vector2(width + sizePad.x, height + sizePad.y);
            _rect.anchoredPosition = new Vector2(cx, cy);
        }
    }
}
