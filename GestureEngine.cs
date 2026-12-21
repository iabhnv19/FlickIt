using System;
using System.Collections.Generic;

namespace MouseGestures;


// ---------------------------------------------------------------------------
// Gesture engine: tracks mouse events and fires gesture names
// ---------------------------------------------------------------------------
public sealed class GestureEngine
{
    public event Action<string> Gesture;

    private readonly List<(int x, int y, DateTime)> _moves = new List<(int x, int y, DateTime)>();
    private DateTime _lastActivity = DateTime.MinValue;
    private int _lastClickButton = -1;
    private int _lastClickX;
    private int _lastClickY;
    private DateTime _lastClickTime;
    private int _consecutiveClicks;
    private bool _dragging;
    private int _dragStartX;
    private int _dragStartY;
    private DateTime _lastFire = DateTime.MinValue;
    private string _lastFireName;
    private bool _hoverFired;

    // MouseMove
    public void MouseMove(int x, int y)
    {
        var now = DateTime.UtcNow;
        _moves.Add((x, y, now));
        if (_moves.Count > 80) _moves.RemoveAt(0);
        _lastActivity = now;
        _hoverFired = false;

        // Drag: press and move more than 12px before release
        if (_dragging && (Math.Abs(x - _dragStartX) > 12 || Math.Abs(y - _dragStartY) > 12))
        {
            _dragging = false;
            Fire("Drag");
        }

        // Shake: rapid oscillation (several moves inside a short window with
        // direction changes and a decent amount of travel)
        if (IsShake()) Fire("Shake");
    }

    // MouseDown
    public void MouseDown(int btn, int x, int y)
    {
        var now = DateTime.UtcNow;
        if (_lastClickButton == btn &&
            (now - _lastClickTime).TotalMilliseconds <= 500 &&
            Math.Abs(x - _lastClickX) <= 30 &&
            Math.Abs(y - _lastClickY) <= 30)
        {
            _consecutiveClicks++;
            if (_consecutiveClicks == 2) Fire("DoubleClick");
            if (_consecutiveClicks >= 3) Fire("TripleClick");
        }
        else
        {
            _consecutiveClicks = 1;
        }

        _lastClickButton = btn;
        _lastClickTime = now;
        _lastClickX = x;
        _lastClickY = y;
        _lastActivity = now;
        _hoverFired = false;

        // start tracking a potential drag
        _dragging = true;
        _dragStartX = x;
        _dragStartY = y;
    }

    // MouseUp
    public void MouseUp()
    {
        _dragging = false;
    }

    // Hover: called periodically; fires if the mouse has been idle for 4s
    public void CheckHover()
    {
        if (IsIdle() && !_hoverFired)
        {
            Fire("Hover");
            _hoverFired = true;
        }
    }

    private bool IsIdle()
    {
        return _lastActivity != DateTime.MinValue &&
               (DateTime.UtcNow - _lastActivity).TotalMilliseconds > 4000;
    }

    // Shake detection over the recent move history
    private bool IsShake()
    {
        var cutoff = DateTime.UtcNow.AddMilliseconds(-1500);
        var pts = new List<(int x, int y)>();
        foreach (var m in _moves)
        {
            if (m.Item3 >= cutoff) pts.Add((m.x, m.y));
        }
        if (pts.Count < 5) return false;

        double total = 0;
        bool altX = false, altY = false;
        int prevX = 0, prevY = 0;
        for (int i = 1; i < pts.Count; i++)
        {
            int dx = pts[i].x - pts[i - 1].x;
            int dy = pts[i].y - pts[i - 1].y;
            total += Math.Sqrt((double)dx * dx + (double)dy * dy);
            if (dx != 0)
            {
                int s = Math.Sign(dx);
                if (prevX != 0 && s != prevX) altX = true;
                if (dx > 0) prevX = 1; else if (dx < 0) prevX = -1;
            }
            if (dy != 0)
            {
                int s = Math.Sign(dy);
                if (prevY != 0 && s != prevY) altY = true;
                if (dy > 0) prevY = 1; else if (dy < 0) prevY = -1;
            }
        }
        return total > 60 && (altX || altY);
    }

    // Fire a gesture (debounced so the same gesture doesn't spam)
    private void Fire(string name)
    {
        var now = DateTime.UtcNow;
        if (_lastFireName != null && name == _lastFireName &&
            (now - _lastFire).TotalMilliseconds < 1500)
        {
            return;
        }
        _lastFire = now;
        _lastFireName = name;
        var h = Gesture;
        if (h != null) h(name);
    }
}
