using UnityEngine;
using Verse;

namespace MedievalStealth
{
    /// <summary>
    /// Self-drawn vertical scroll pane for RimWorld 1.7, where the engine IMGUI scrollbar
    /// is not rendered and wheel scrolling cannot be relied on. Clipping and translation
    /// use Widgets.BeginGroup; wheel, keyboard paging, track clicks and thumb dragging are
    /// handled here so every settings row stays reachable.
    /// </summary>
    public sealed class MSFScrollPane
    {
        private const float TrackWidth = 16f;
        private const float ThumbInset = 2f;
        private const float MinThumbHeight = 24f;
        private const float WheelStep = 40f;

        /// <summary>Horizontal space reserved on the right for the scrollbar.</summary>
        public const float WidthReserve = 18f;

        private Vector2 scroll;
        private float contentHeight;
        private bool dragging;
        private float dragOffset;

        public MSFScrollPane(float initialContentHeight = 600f)
        {
            contentHeight = Mathf.Max(1f, initialContentHeight);
        }

        public float ScrollY => scroll.y;

        public void SetContentHeight(float height)
        {
            contentHeight = Mathf.Max(1f, height);
        }

        /// <summary>Handles input, opens the clipped content group and returns the content rect.</summary>
        public Rect Begin(Rect outRect)
        {
            float visibleHeight = Mathf.Max(1f, outRect.height);
            float maxScroll = Mathf.Max(0f, contentHeight - visibleHeight);
            HandleInput(outRect, visibleHeight, maxScroll);
            scroll.x = 0f;
            scroll.y = Mathf.Clamp(scroll.y, 0f, maxScroll);
            Widgets.BeginGroup(outRect);
            return new Rect(0f, -scroll.y, Mathf.Max(1f, outRect.width - WidthReserve), contentHeight);
        }

        /// <summary>Closes the content group and draws the scrollbar on top of the pane.</summary>
        public void End(Rect outRect)
        {
            Widgets.EndGroup();
            DrawScrollbar(outRect);
        }

        private void HandleInput(Rect outRect, float visibleHeight, float maxScroll)
        {
            Event current = Event.current;
            if (current == null)
                return;

            if (maxScroll <= 0f)
            {
                dragging = false;
                return;
            }

            float thumbHeight = ThumbHeight(visibleHeight);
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
            float visibleHeight = Mathf.Max(1f, outRect.height);
            float maxScroll = Mathf.Max(0f, contentHeight - visibleHeight);
            if (maxScroll <= 0f)
                return;

            float thumbHeight = ThumbHeight(visibleHeight);
            float thumbY = ThumbY(outRect, maxScroll, thumbHeight);
            Rect track = TrackRect(outRect);
            Rect thumb = new Rect(track.x + ThumbInset, thumbY, TrackWidth - ThumbInset * 2f, thumbHeight);
            Widgets.DrawBoxSolid(track, new Color(0.07f, 0.07f, 0.08f, 0.9f));
            Widgets.DrawBoxSolid(thumb, dragging
                ? new Color(0.78f, 0.78f, 0.8f, 0.98f)
                : new Color(0.62f, 0.62f, 0.64f, 0.95f));
        }

        private float ThumbHeight(float visibleHeight)
        {
            float ratio = Mathf.Clamp01(visibleHeight / Mathf.Max(1f, contentHeight));
            return Mathf.Clamp(visibleHeight * ratio, MinThumbHeight, visibleHeight);
        }

        private float ThumbY(Rect outRect, float maxScroll, float thumbHeight)
        {
            if (maxScroll <= 0f)
                return outRect.y;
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
