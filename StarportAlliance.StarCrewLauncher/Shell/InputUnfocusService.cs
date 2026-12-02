using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.System;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class InputUnfocusService
{
    private readonly UIElement _root;

    internal InputUnfocusService(UIElement root)
    {
        ArgumentNullException.ThrowIfNull(root);
        _root = root;
    }

    internal void Attach()
    {
        _root.AddHandler(
            UIElement.PointerPressedEvent,
            new PointerEventHandler(Root_PointerPressed),
            true
        );
        _root.AddHandler(
            UIElement.PointerReleasedEvent,
            new PointerEventHandler(Root_PointerReleased),
            true
        );
        _root.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(Root_KeyDown), true);
    }

    internal void Detach()
    {
        _root.RemoveHandler(
            UIElement.PointerPressedEvent,
            new PointerEventHandler(Root_PointerPressed)
        );
        _root.RemoveHandler(
            UIElement.PointerReleasedEvent,
            new PointerEventHandler(Root_PointerReleased)
        );
        _root.RemoveHandler(UIElement.KeyDownEvent, new KeyEventHandler(Root_KeyDown));
    }

    private void Root_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        _ = sender;
        if (e.Key != VirtualKey.Escape || e.OriginalSource is not (TextBox or PasswordBox))
        {
            return;
        }

        e.Handled = true;
        Defocus();
    }

    private void Root_PointerPressed(object sender, PointerRoutedEventArgs e) =>
        TryDefocusFromPointer(sender, e.OriginalSource);

    private void Root_PointerReleased(object sender, PointerRoutedEventArgs e) =>
        TryDefocusFromPointer(sender, e.OriginalSource);

    private void TryDefocusFromPointer(object sender, object? source)
    {
        if (
            (sender as UIElement)?.XamlRoot is not { } xamlRoot
            || FocusManager.GetFocusedElement(xamlRoot) is not Control focused
            || focused is not (TextBox or PasswordBox)
        )
        {
            return;
        }

        for (
            DependencyObject? node = source as DependencyObject;
            node is not null;
            node = VisualTreeHelper.GetParent(node)
        )
        {
            if (node == focused)
            {
                return;
            }
        }

        Defocus();
    }

    private void Defocus() => _root.Focus(FocusState.Pointer);
}
