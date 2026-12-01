using UnityEngine;

namespace WheatHarvest
{
    internal sealed class FarmBookView
    {
        private readonly FarmBoundBook binding;
        private readonly Transform book;
        private readonly float halfWidth, halfDepth, minimumDistance;
        private Vector3 origin;
        private Quaternion orientation;
        private float blend;
        private Vector2 pagePointer;
        private Rect pressed;

        internal bool Open { get; private set; }
        internal bool HasCamera => Open || blend > 0f;
        internal bool Ready => Open && blend >= .98f;
        internal float InkOpacity => Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.75f,.99f,blend));

        internal FarmBookView(FarmBoundBook binding, float halfWidth, float halfDepth, float minimumDistance)
        {
            this.binding = binding;
            book = binding.Root;
            this.halfWidth = halfWidth;
            this.halfDepth = halfDepth;
            this.minimumDistance = minimumDistance;
        }

        internal void Begin(Camera camera)
        {
            origin = camera.transform.position;
            orientation = camera.transform.rotation;
            Open = true;
        }

        internal void Close()
        {
            Open = false;
            pressed = default;
        }

        internal void MoveCamera(Camera camera, float delta)
        {
            blend = Mathf.MoveTowards(blend, Open ? 1f : 0f, delta * 1.82f);
            float t = Mathf.SmoothStep(0f, 1f, blend);
            binding.SetOpen(Mathf.InverseLerp(.040f,.84f,blend));
            float tangent = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
            float distance = Mathf.Max(minimumDistance, Mathf.Max(halfWidth * 1.125f / camera.aspect,
                halfDepth * 1.23f) / tangent);
            Vector3 position = book.TransformPoint(new Vector3(0f,distance,.010f));
            Quaternion rotation = Quaternion.LookRotation(-book.up, book.forward);
            camera.transform.SetPositionAndRotation(Vector3.Lerp(origin, position, t), Quaternion.Slerp(orientation, rotation, t));
        }

        internal bool PageMatrix(Camera camera, out Matrix4x4 matrix, out Vector2 pointer)
        {
            float paper=binding.PageTop+.017f;
            Vector3 upper = camera.WorldToScreenPoint(book.TransformPoint(new Vector3(-halfWidth,paper,halfDepth)));
            Vector3 lower = camera.WorldToScreenPoint(book.TransformPoint(new Vector3(halfWidth,paper,-halfDepth)));
            float scale = (lower.x - upper.x) / 1000f;
            if (upper.z <= 0f || lower.z <= 0f || scale <= 0f)
            {
                matrix = default;
                pointer = default;
                return false;
            }

            var pageOrigin = new Vector2(upper.x, Screen.height - upper.y - scale * 36f);
            pointer = (Event.current.mousePosition - pageOrigin) / scale;
            pagePointer = pointer;
            if (Event.current.type == EventType.MouseDown)
                pressed = default;
            matrix = Matrix4x4.TRS(pageOrigin, Quaternion.identity, new Vector3(scale, scale, 1f));
            return true;
        }

        internal bool Click(Rect rect)
        {
            Event input = Event.current;
            if (!Ready || input.button != 0 || !rect.Contains(pagePointer))
                return false;
            if (input.type == EventType.MouseDown)
            {
                pressed = rect;
                input.Use();
            }
            else if (input.type == EventType.MouseUp && pressed == rect)
            {
                pressed = default;
                input.Use();
                return true;
            }
            return false;
        }

        internal static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            color.a *= previous.a;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
