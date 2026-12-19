using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Self-contained vertical scroll controller for RimWorld 1.7.
    /// The 1.7 UI backend neither paints the engine scroll view scrollbar nor reliably
    /// applies wheel input, and nested GUI groups around Listing_Standard clipped the
    /// panel. Callers therefore draw only the rows that fit inside the viewport and use
    /// this class for the scroll offset, wheel/page keys, scrollbar track/thumb and
    /// explicit page-step buttons.
    /// </summary>
    public sealed class MSFScrollPane
    {
        private const float TrackWidth = 14f;
        private const float ThumbInset = 2f;
        private const float MinThumbHeight = 24f;
        private const float WheelStep = 48f;

        /// <summary>Horizontal space reserved on the right for the scrollbar.</summary>
        public const float WidthReserve = 20f;

        private float scrollY;
        private float contentHeight;
        private float viewHeight = 1f;
        private bool dragging;
        private float dragOffset;

        public float ScrollY => scrollY;
        public float ViewHeight => viewHeight;
        public float MaxScroll => Mathf.Max(0f, contentHeight - viewHeight);
        public bool Dragging => dragging;

        public void SetContent(float contentHeight, float viewHeight)
        {
            this.contentHeight = Mathf.Max(0f, contentHeight);
            this.viewHeight = Mathf.Max(1f, viewHeight);
            scrollY = Mathf.Clamp(scrollY, 0f, MaxScroll);
        }

        public void ScrollTo(float y)
        {
            scrollY = Mathf.Clamp(y, 0f, MaxScroll);
        }

        public void ScrollBy(float delta)
        {
            scrollY = Mathf.Clamp(scrollY + delta, 0f, MaxScroll);
        }

        /// <summary>
        /// Processes wheel, page keys and scrollbar mouse input for the viewport rect.
        /// Returns true when the scroll offset changed.
        /// </summary>
        public bool HandleInput(Rect viewport)
        {
            Event current = Event.current;
            if (current == null)
                return false;

            float max = MaxScroll;
            if (max <= 0f)
            {
                dragging = false;
                scrollY = 0f;
                return false;
            }

            Vector2 mouse = current.mousePosition;
            float before = scrollY;
            switch (current.type)
            {
                case EventType.ScrollWheel:
                    if (viewport.Contains(mouse))
                    {
                        scrollY = Mathf.Clamp(scrollY + current.delta.y * WheelStep, 0f, max);
                        current.Use();
                    }
                    break;
                case EventType.KeyDown:
                    if (viewport.Contains(mouse))
                    {
                        if (current.keyCode == KeyCode.PageDown)
                            scrollY = Mathf.Clamp(scrollY + viewHeight * 0.85f, 0f, max);
                        else if (current.keyCode == KeyCode.PageUp)
                            scrollY = Mathf.Clamp(scrollY - viewHeight * 0.85f, 0f, max);
                        else if (current.keyCode == KeyCode.Home)
                            scrollY = 0f;
                        else if (current.keyCode == KeyCode.End)
                            scrollY = max;
                        else
                            break;
                        current.Use();
                    }
                    break;
                case EventType.MouseDown:
                    if (current.button == 0 && TrackRect(viewport).Contains(mouse))
                    {
                        Rect thumb = ThumbRect(viewport);
                        if (thumb.Contains(mouse))
                        {
                            dragOffset = mouse.y - thumb.y;
                        }
                        else
                        {
                            dragOffset = thumb.height * 0.5f;
                            scrollY = ScrollForThumbTop(mouse.y - dragOffset, viewport, max, thumb.height);
                        }
                        dragging = true;
                        current.Use();
                    }
                    break;
                case EventType.MouseDrag:
                    if (dragging)
                    {
                        float thumbHeight = ThumbHeight(viewHeight, contentHeight);
                        scrollY = ScrollForThumbTop(mouse.y - dragOffset, viewport, max, thumbHeight);
                        current.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (dragging)
                    {
                        dragging = false;
                        current.Use();
                    }
                    break;
            }
            return scrollY != before;
        }

        public void DrawScrollbar(Rect viewport)
        {
            if (MaxScroll <= 0f)
                return;
            Rect track = TrackRect(viewport);
            Rect thumb = ThumbRect(viewport);
            Widgets.DrawBoxSolid(track, new Color(0.07f, 0.07f, 0.08f, 0.85f));
            Widgets.DrawBoxSolid(thumb, dragging
                ? new Color(0.80f, 0.80f, 0.82f, 1f)
                : new Color(0.60f, 0.60f, 0.62f, 0.95f));
        }

        private Rect TrackRect(Rect viewport)
        {
            return new Rect(viewport.xMax - TrackWidth, viewport.y, TrackWidth, viewport.height);
        }

        private Rect ThumbRect(Rect viewport)
        {
            float max = MaxScroll;
            float thumbHeight = ThumbHeight(viewHeight, contentHeight);
            float thumbY = viewport.y;
            if (max > 0f)
            {
                float travel = Mathf.Max(1f, viewport.height - thumbHeight);
                thumbY = viewport.y + Mathf.Clamp01(scrollY / max) * travel;
            }
            return new Rect(viewport.xMax - TrackWidth + ThumbInset, thumbY,
                TrackWidth - ThumbInset * 2f, thumbHeight);
        }

        private static float ThumbHeight(float visibleHeight, float totalHeight)
        {
            float visible = Mathf.Max(1f, visibleHeight);
            float ratio = Mathf.Clamp01(visible / Mathf.Max(1f, totalHeight));
            return Mathf.Clamp(visible * ratio, MinThumbHeight, visible);
        }

        private static float ScrollForThumbTop(float thumbTop, Rect viewport, float maxScroll, float thumbHeight)
        {
            float travel = Mathf.Max(1f, viewport.height - thumbHeight);
            return Mathf.Clamp01((thumbTop - viewport.y) / travel) * maxScroll;
        }
    }
}
