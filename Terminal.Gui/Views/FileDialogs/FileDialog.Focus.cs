namespace Terminal.Gui.Views;

public partial class FileDialog
{
    // Tab and Shift+Tab move through the path box, the list, Find, the type filter, Cancel and OK in that order, and wrap.
    // The table container and the button row restore focus to the SubView that had it last when focus re-enters them,
    // so the chain is flattened here: the dialog moves focus straight to the next (or previous) entry of this order.
    /// <inheritdoc/>
    protected override bool OnAdvancingFocus (NavigationDirection direction, TabBehavior? behavior)
    {
        if (behavior != TabBehavior.TabStop)
        {
            return base.OnAdvancingFocus (direction, behavior);
        }

        View? next = GetNextInTabOrder (direction);

        if (next is null)
        {
            return base.OnAdvancingFocus (direction, behavior);
        }

        return next.SetFocus ();
    }

    // Arrow keys reach this only when the focused subview did not handle them. They never move focus into the type
    // filter (Find's Down and Cancel's Left/Up would otherwise land on it): only Tab, Shift+Tab and the mouse do.
    /// <inheritdoc/>
    protected override bool OnKeyDown (Key key)
    {
        if (key.KeyCode is not (KeyCode.CursorDown or KeyCode.CursorRight or KeyCode.CursorUp or KeyCode.CursorLeft))
        {
            return base.OnKeyDown (key);
        }

        bool forward = key.KeyCode is KeyCode.CursorDown or KeyCode.CursorRight;
        View? next = GetNextInTabOrder (forward ? NavigationDirection.Forward : NavigationDirection.Backward);

        if (next is null || next != _typeFilterDropDown)
        {
            return base.OnKeyDown (key);
        }

        // Handled: focus stays where it is
        return true;
    }

    // The focusable views in Tab order. The table container and the button row are replaced by their own SubViews, so
    // the order does not depend on which SubView they last restored.
    private List<View> GetTabOrder ()
    {
        List<View> order = [];

        foreach (View view in GetFocusChain (NavigationDirection.Forward, TabBehavior.TabStop))
        {
            if (view == _tableViewContainer || view == _buttonContainer)
            {
                order.AddRange (view.GetFocusChain (NavigationDirection.Forward, TabBehavior.TabStop));

                continue;
            }

            order.Add (view);
        }

        return order;
    }

    // Returns the entry after (or before) the view that has focus, wrapping at either end, or null when no entry of the
    // Tab order has focus.
    private View? GetNextInTabOrder (NavigationDirection direction)
    {
        List<View> order = GetTabOrder ();
        int index = order.FindIndex (v => v.HasFocus);

        if (index < 0 || order.Count < 2)
        {
            return null;
        }

        int step = direction == NavigationDirection.Forward ? 1 : -1;

        return order [(index + step + order.Count) % order.Count];
    }
}
