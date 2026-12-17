using System.Collections.Generic;
using UnityEngine;

namespace TowerWar
{
    /// <summary>
    /// Mavi kuleden surukle-birak: hat acar / yonunu cevirir.
    /// Bos alandan surukleme: uzerinden gecilen mavi hatlari keser. Sag tik: hatti siler.
    /// </summary>
    public class InputController : MonoBehaviour
    {
        private enum Gesture { None, Connecting, Cutting }

        private const Team PlayerTeam = Team.Blue;

        [SerializeField] private Camera worldCamera;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private ConnectionManager connections;
        [SerializeField] private LineRenderer previewLine;
        [SerializeField] private LineRenderer cutTrail;
        [SerializeField] private Color validColor = new Color(0.45f, 0.95f, 1f, 0.9f);
        [SerializeField] private Color freeColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] private Color blockedColor = new Color(1f, 0.35f, 0.3f, 0.8f);
        [SerializeField] private float rightClickRadius = 0.35f;
        [SerializeField] private int trailPoints = 10;

        private readonly PointerInput pointer = new PointerInput();
        private readonly List<Vector3> trail = new List<Vector3>();
        private MaterialPropertyBlock previewBlock;
        private Gesture gesture;
        private Tower source;
        private Tower hovered;
        private Vector2 lastPoint;

        private void Update()
        {
            pointer.Poll();
            Vector2 point = worldCamera.ScreenToWorldPoint(pointer.ScreenPosition);

            if (pointer.RightClicked && !pointer.IsOverUI())
                connections.Remove(connections.FindNearest(point, rightClickRadius, PlayerTeam));

            if (pointer.PressedThisFrame) BeginGesture(point);
            else if (pointer.ReleasedThisFrame) EndGesture(point);
            else if (pointer.IsPressed) ContinueGesture(point);
        }

        private void BeginGesture(Vector2 point)
        {
            if (pointer.IsOverUI()) return;

            lastPoint = point;
            Tower tower = levelManager.FindTowerAt(point);
            if (tower != null && tower.Team == PlayerTeam)
            {
                gesture = Gesture.Connecting;
                source = tower;
                source.SetSelected(true);
                previewLine.positionCount = 2;
                previewLine.sortingOrder = SortingOrders.Preview;
                UpdatePreview(point);
                previewLine.enabled = true;
            }
            else
            {
                gesture = Gesture.Cutting;
                trail.Clear();
                cutTrail.sortingOrder = SortingOrders.Label;
                cutTrail.positionCount = 0;
                cutTrail.enabled = true;
            }
        }

        private void ContinueGesture(Vector2 point)
        {
            if (gesture == Gesture.Connecting)
            {
                // Surukleme sirasinda kule dusmanin eline gecmis olabilir.
                if (source == null || source.Team != PlayerTeam) CancelGesture();
                else UpdatePreview(point);
            }
            else if (gesture == Gesture.Cutting)
            {
                if ((point - lastPoint).sqrMagnitude < 0.0004f) return;
                connections.CutAcross(lastPoint, point, PlayerTeam);
                UpdateTrail(point);
                lastPoint = point;
            }
        }

        private void EndGesture(Vector2 point)
        {
            if (gesture == Gesture.Connecting && source != null && source.Team == PlayerTeam)
                connections.TryConnect(source, levelManager.FindTowerAt(point));
            else if (gesture == Gesture.Cutting)
                connections.CutAcross(lastPoint, point, PlayerTeam);
            CancelGesture();
        }

        public void CancelGesture()
        {
            gesture = Gesture.None;
            if (source != null) source.SetSelected(false);
            source = null;
            SetHovered(null);
            if (previewLine != null) previewLine.enabled = false;
            if (cutTrail != null) cutTrail.enabled = false;
        }

        private void UpdatePreview(Vector2 point)
        {
            Tower target = levelManager.FindTowerAt(point);
            if (target == source) target = null;
            SetHovered(target);

            Color color = source.HasFreeSlot ? freeColor : blockedColor;
            Vector2 end = point;
            if (target != null)
            {
                ConnectResult result = connections.Evaluate(source, target);
                bool ok = result == ConnectResult.Created || result == ConnectResult.Reversed;
                color = ok ? validColor : blockedColor;
                end = target.Position;
            }
            previewLine.startColor = color;
            previewLine.endColor = color;
            ConnectionLine.Apply(previewLine, ref previewBlock, source.Position, end, 1.8f);
        }

        private void SetHovered(Tower tower)
        {
            if (hovered == tower) return;
            if (hovered != null && hovered != source) hovered.SetSelected(false);
            hovered = tower;
            if (hovered != null) hovered.SetSelected(true);
        }

        private void UpdateTrail(Vector2 point)
        {
            trail.Add(new Vector3(point.x, point.y, 0f));
            if (trail.Count > trailPoints) trail.RemoveAt(0);
            cutTrail.positionCount = trail.Count;
            for (int i = 0; i < trail.Count; i++) cutTrail.SetPosition(i, trail[i]);
        }
    }
}
