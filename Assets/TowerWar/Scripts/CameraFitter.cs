using UnityEngine;

namespace TowerWar
{
    /// <summary>
    /// Her ekran oraninda oyun alaninin tamamini gosterir ve arka plani ekrani kaplayacak kadar buyutur.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFitter : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer background;
        [SerializeField, Tooltip("Gorunmesi gereken alan (dunya birimi)")] private Vector2 playArea = new Vector2(18.4f, 11.25f);

        private Camera cam;
        private float appliedAspect;
        private Sprite appliedSprite;

        private void Awake() { cam = GetComponent<Camera>(); }

        private void LateUpdate()
        {
            if (Mathf.Approximately(cam.aspect, appliedAspect) && background.sprite == appliedSprite) return;
            appliedAspect = cam.aspect;
            appliedSprite = background.sprite;

            cam.orthographicSize = Mathf.Max(playArea.y, playArea.x / cam.aspect) * 0.5f;
            transform.position = new Vector3(0f, 0f, -10f);
            if (appliedSprite == null) return;

            float viewHeight = cam.orthographicSize * 2f;
            Vector2 size = appliedSprite.bounds.size;
            float scale = Mathf.Max(viewHeight / size.y, viewHeight * cam.aspect / size.x);
            background.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
