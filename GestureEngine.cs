using System;
using System.Collections.Generic;
using System.Linq;

namespace MouseGestures;

// ---------------------------------------------------------------------------
// Gesture engine: tracks mouse events and fires gesture names
// ---------------------------------------------------------------------------
public sealed class GestureEngine
{
    public event Action<string> Gesture;

    private readonly object _sync = new object();
    private readonly List<(int x, int y, DateTime time)> _moves = new List<(int x, int y, DateTime time)>();
    private readonly List<(int x, int y, DateTime time)> _stroke = new List<(int x, int y, DateTime time)>();

    private DateTime _lastActivity = DateTime.MinValue;
    private bool _dragging;
    private int _dragStartX;
    private int _dragStartY;
    private DateTime _lastFire = DateTime.MinValue;
    private string _lastFireName;
    private bool _hoverFired;

    // MouseMove
    public void MouseMove(int x, int y)
    {
        lock (_sync)
        {
            DateTime now = DateTime.UtcNow;
            _moves.Add((x, y, now));
            if (_moves.Count > 120) _moves.RemoveAt(0);
            _lastActivity = now;
            _hoverFired = false;

            if (_dragging)
            {
                _stroke.Add((x, y, now));
                if (_stroke.Count > 240) _stroke.RemoveAt(0);
            }

            if (IsShake()) Fire("Shake");
        }
    }

    // MouseDown starts a stroke. The button itself is no longer a gesture.
    public void MouseDown(int btn, int x, int y)
    {
        lock (_sync)
        {
            DateTime now = DateTime.UtcNow;
            _dragging = true;
            _dragStartX = x;
            _dragStartY = y;
            _stroke.Clear();
            _stroke.Add((x, y, now));
            _lastActivity = now;
            _hoverFired = false;
        }
    }

    // MouseUp ends the stroke: a closed round path is a Circle, otherwise a
    // sufficiently long straight-ish move is a Drag.
    public void MouseUp()
    {
        lock (_sync)
        {
            if (!_dragging) return;
            _dragging = false;
            _lastActivity = DateTime.UtcNow;
            _hoverFired = false;

            if (IsCircle(_stroke))
            {
                Fire("Circle");
            }
            else if (MovedPastDragThreshold())
            {
                Fire("Drag");
            }

            _stroke.Clear();
        }
    }

    // Hover: called periodically; fires if the mouse has been idle for 4s.
    public void CheckHover()
    {
        lock (_sync)
        {
            if (IsIdle() && !_hoverFired)
            {
                Fire("Hover");
                _hoverFired = true;
            }
        }
    }

    private bool IsIdle()
    {
        return _lastActivity != DateTime.MinValue &&
               (DateTime.UtcNow - _lastActivity).TotalMilliseconds > 4000;
    }

    private bool MovedPastDragThreshold()
    {
        if (_stroke.Count == 0) return false;
        var start = _stroke[0];
        var end = _stroke[_stroke.Count - 1];
        return Math.Abs(end.x - _dragStartX) > 12 ||
               Math.Abs(end.y - _dragStartY) > 12 ||
               Math.Abs(end.x - start.x) > 12 ||
               Math.Abs(end.y - start.y) > 12;
    }

    // Shake: fast left/right oscillation in the last ~1.2 seconds.
    private bool IsShake()
    {
        DateTime cutoff = DateTime.UtcNow.AddMilliseconds(-1200);
        var pts = _moves.Where(m => m.time >= cutoff).ToList();
        if (pts.Count < 5) return false;

        double horizontal = 0;
        double vertical = 0;
        int direction = 0;
        int directionChanges = 0;

        for (int i = 1; i < pts.Count; i++)
        {
            int dx = pts[i].x - pts[i - 1].x;
            int dy = pts[i].y - pts[i - 1].y;
            horizontal += Math.Abs(dx);
            vertical += Math.Abs(dy);

            if (dx == 0) continue;
            int sign = Math.Sign(dx);
            if (direction != 0 && sign != direction) directionChanges++;
            direction = sign;
        }

        double elapsed = (pts[pts.Count - 1].time - pts[0].time).TotalMilliseconds;
        return directionChanges >= 3 &&
               horizontal >= 120 &&
               horizontal > vertical * 2 &&
               elapsed <= 1200;
    }

    // Circle: a closed, roughly round path drawn while a button is held.
    private static bool IsCircle(List<(int x, int y, DateTime time)> stroke)
    {
        if (stroke.Count < 12) return false;

        DateTime cutoff = DateTime.UtcNow.AddMilliseconds(-2500);
        var pts = stroke.Where(p => p.time >= cutoff).ToList();
        if (pts.Count < 12) return false;

        double cx = pts.Average(p => p.x);
        double cy = pts.Average(p => p.y);

        var radii = pts.Select(p => Math.Sqrt(Math.Pow(p.x - cx, 2) + Math.Pow(p.y - cy, 2))).ToList();
        double meanRadius = radii.Average();
        if (meanRadius < 25 || meanRadius > 400) return false;

        double variance = radii.Average(r => Math.Pow(r - meanRadius, 2));
        double stdDev = Math.Sqrt(variance);
        if (stdDev / meanRadius > 0.35) return false;

        double totalAngle = 0;
        int direction = 0;
        int consistent = 0;
        int deltas = 0;

        for (int i = 1; i < pts.Count; i++)
        {
            double a0 = Math.Atan2(pts[i - 1].y - cy, pts[i - 1].x - cx);
            double a1 = Math.Atan2(pts[i].y - cy, pts[i].x - cx);
            double delta = a1 - a0;
            while (delta > Math.PI) delta -= 2 * Math.PI;
            while (delta < -Math.PI) delta += 2 * Math.PI;

            totalAngle += delta;
            if (Math.Abs(delta) < 0.01) continue;

            deltas++;
            int sign = Math.Sign(delta);
            if (direction == 0) direction = sign;
            else if (sign == direction) consistent++;
        }

        if (deltas < 8) return false;
        if ((double)consistent / deltas < 0.8) return false;
        if (Math.Abs(totalAngle) < 4.7 || Math.Abs(totalAngle) > 10) return false;

        var first = pts[0];
        var last = pts[pts.Count - 1];
        double closeDistance = Math.Sqrt(Math.Pow(last.x - first.x, 2) + Math.Pow(last.y - first.y, 2));
        if (closeDistance > Math.Max(30, meanRadius * 0.5)) return false;

        double pathLength = 0;
        for (int i = 1; i < pts.Count; i++)
        {
            pathLength += Math.Sqrt(
                Math.Pow(pts[i].x - pts[i - 1].x, 2) +
                Math.Pow(pts[i].y - pts[i - 1].y, 2));
        }
        return pathLength >= 2 * Math.PI * meanRadius * 0.6;
    }

    // Fire a gesture (debounced so the same gesture doesn't spam).
    private void Fire(string name)
    {
        DateTime now = DateTime.UtcNow;
        if (_lastFireName != null && name == _lastFireName &&
            (now - _lastFire).TotalMilliseconds < 1500)
        {
            return;
        }
        _lastFire = now;
        _lastFireName = name;
        Gesture?.Invoke(name);
    }
}
