using UnityEngine;

namespace NavesShooter.UI.Menu
{
    // El `fit` de la maqueta: cuadrado de lado min(maxSize, parentFraction × alto del padre). Anchors colapsados.
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class FitToParent : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float maxSize = 100f;
        [SerializeField, Range(0f, 1f)] private float parentFraction = 1f;

        public void Configure(float max, float fraction)
        {
            maxSize = max;
            parentFraction = fraction;
            Apply();
        }

        private void OnEnable() => Apply();
        private void Update() => Apply();

        private void Apply()
        {
            var rect = (RectTransform)transform;
            var parent = rect.parent as RectTransform;
            if (parent == null) return;
            float side = Mathf.Min(maxSize, parentFraction * parent.rect.height);
            if (!Mathf.Approximately(rect.sizeDelta.x, side) || !Mathf.Approximately(rect.sizeDelta.y, side))
                rect.sizeDelta = new Vector2(side, side);
        }
    }
}
