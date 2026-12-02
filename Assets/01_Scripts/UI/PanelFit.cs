using UnityEngine;

namespace Skyfall.UI
{
    /// <summary>
    /// Ajusta el contenido de un panel para que siempre quepa en el espacio disponible.
    /// Reduce uniformemente la escala (nunca la aumenta) manteniendo el anclaje superior
    /// izquierdo, de modo que en pantallas pequeñas o con la UI ampliada no se recorte
    /// ninguna opción del menú.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PanelFit : MonoBehaviour
    {
        private RectTransform content;
        private Vector2 designSize;
        private Vector2 lastHostSize = new Vector2(-1f, -1f);

        /// <summary>
        /// <paramref name="design"/> es el tamaño mínimo del panel, ya con sus márgenes,
        /// para el que el contenido se dibuja al 100%.
        /// </summary>
        public void Configure(RectTransform contentRect, Vector2 design)
        {
            content = contentRect;
            designSize = design;
            lastHostSize = new Vector2(-1f, -1f);
            Apply();
        }

        private void OnEnable()
        {
            Apply();
        }

        private void LateUpdate()
        {
            var host = (RectTransform)transform;
            if (host.rect.size == lastHostSize)
                return;

            Apply();
        }

        private void Apply()
        {
            if (content == null || designSize.x <= 0f || designSize.y <= 0f)
                return;

            var host = (RectTransform)transform;
            Vector2 size = host.rect.size;
            lastHostSize = size;

            float scale = Mathf.Min(1f, size.x / designSize.x, size.y / designSize.y);
            content.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
