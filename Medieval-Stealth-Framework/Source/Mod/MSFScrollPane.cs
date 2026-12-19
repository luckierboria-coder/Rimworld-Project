using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Overlay scrollbar for the engine scroll view on RimWorld 1.7. The engine scroll view
    /// still clips and translates the content, but its own scrollbar is not rendered by the
    /// 1.7 UI backend. This class keeps Widgets.BeginScrollView/EndScrollView for clipping
    /// and adds a visible track/thumb plus wheel, track-click and thumb-drag handling.
    /// </summary>
    public sealed class MSFScrollPane
    {
        private const float TrackWidth = 16f;
        private const float ThumbInset = 2f;
        private const float MinThumbHeight = 24f;
        private const float WheelStep = 40f;

        /// <summary>Horizontal space reserved on the right for the scrollbar.</summary>
        public const float WidthReserve = 20f;

        private Vector2 scroll;
        private float contentHeight;
        private bool dragging;
        private float dragOffset;

        public MSFScrollPane(float initialContentHeight = 600f)
        {
            contentHeight = Mathf.Max(1f, initialContentHeight);
        }

        public float ContentHeight => contentHeight;

        public void SetContentHeight(float height)
        {
            contentHeight = Mathf.Max(1f, height);
        }

        /// <summary>Handles wheel/track/thumb input, then opens the engine scroll view.</summary>
        public void Begin(Rect outRect, Rect viewRect)
        {
            HandleInput(outRect, viewRect.height);
            scroll.x = 0f;
            Widgets.BeginScrollView(outRect, ref scroll, viewRect);
        }

        /// <summary>Closes the engine scroll view and draws the overlay scrollbar.</summary>
        public void End(Rect outRect)
        {
            Widgets.EndScrollView();
            DrawScrollbar(outRect);
        }

        private void HandleInput(Rect outRect, float viewHeight)
        {
            Event current = Event.current;
            if (current == null)
                return;

            float maxScroll = Mathf.Max(0f, viewHeight - outRect.height);
            if (maxScroll <= 0f)
            {
                dragging = false;
                scroll.y = 0f;
                return;
            }

            float visibleHeight = Mathf.Max(1f, outRect.height);
            float thumbHeight = ThumbHeight(visibleHeight, viewHeight);
            float thumbY = ThumbY(outRect, maxScroll, thumbHeight);
            Rect track = TrackRect(outRect);
            Rect thumb = new Rect(track.x + ThumbInset, thumbY, TrackWidth - ThumbInset * 2f, thumbHeight);
            Vector2 mouse = current.mousePosition;

            switch (current.type)
            {
                case EventType.ScrollWheel:
                    if (outRect.Contains(mouse))
                    {
                        scroll.y = Mathf.Clamp(scroll.y + current.delta.y * WheelStep, 0f, maxScroll);
                        current.Use();
                    }
                    break;
                case EventType.KeyDown:
                    if (outRect.Contains(mouse))
                    {
                        if (current.keyCode == KeyCode.PageDown)
                            scroll.y = Mathf.Clamp(scroll.y + visibleHeight * 0.9f, 0f, maxScroll);
                        else if (current.keyCode == KeyCode.PageUp)
                            scroll.y = Mathf.Clamp(scroll.y - visibleHeight * 0.9f, 0f, maxScroll);
                        else if (current.keyCode == KeyCode.Home)
                            scroll.y = 0f;
                        else if (current.keyCode == KeyCode.End)
                            scroll.y = maxScroll;
                        else
                            break;
                        current.Use();
                    }
                    break;
                case EventType.MouseDown:
                    if (current.button == 0 && track.Contains(mouse))
                    {
                        if (thumb.Contains(mouse))
                            dragOffset = mouse.y - thumb.y;
                        else
                        {
                            dragOffset = thumbHeight * 0.5f;
                            scroll.y = ScrollForThumbTop(mouse.y - dragOffset, outRect, maxScroll, thumbHeight);
                        }
                        dragging = true;
                        current.Use();
                    }
                    break;
                case EventType.MouseDrag:
                    if (dragging)
                    {
                        scroll.y = ScrollForThumbTop(mouse.y - dragOffset, outRect, maxScroll, thumbHeight);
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
        }

        private void DrawScrollbar(Rect outRect)
        {
            float viewHeight = Mathf.Max(contentHeight, outRect.height);
            float maxScroll = Mathf.Max(0f, viewHeight - outRect.height);
            if (maxScroll <= 0f)
                return;

            float visibleHeight = Mathf.Max(1f, outRect.height);
            float thumbHeight = ThumbHeight(visibleHeight, viewHeight);
            float thumbY = ThumbY(outRect, maxScroll, thumbHeight);
            Rect track = TrackRect(outRect);
            Rect thumb = new Rect(track.x + ThumbInset, thumbY, TrackWidth - ThumbInset * 2f, thumbHeight);
            Widgets.DrawBoxSolid(track, new Color(0.07f, 0.07f, 0.08f, 0.9f));
            Widgets.DrawBoxSolid(thumb, dragging
                ? new Color(0.78f, 0.78f, 0.8f, 0.98f)
                : new Color(0.62f, 0.62f, 0.64f, 0.95f));
        }

        private static float ThumbHeight(float visibleHeight, float viewHeight)
        {
            float ratio = Mathf.Clamp01(visibleHeight / Mathf.Max(1f, viewHeight));
            return Mathf.Clamp(visibleHeight * ratio, MinThumbHeight, visibleHeight);
        }

        private float ThumbY(Rect outRect, float maxScroll, float thumbHeight)
        {
            float travel = Mathf.Max(1f, outRect.height - thumbHeight);
            return outRect.y + Mathf.Clamp01(scroll.y / maxScroll) * travel;
        }

        private static float ScrollForThumbTop(float thumbTop, Rect outRect, float maxScroll, float thumbHeight)
        {
            float travel = Mathf.Max(1f, outRect.height - thumbHeight);
            return Mathf.Clamp01((thumbTop - outRect.y) / travel) * maxScroll;
        }

        private static Rect TrackRect(Rect outRect)
        {
            return new Rect(outRect.xMax - TrackWidth, outRect.y, TrackWidth, outRect.height);
        }
    }
}
