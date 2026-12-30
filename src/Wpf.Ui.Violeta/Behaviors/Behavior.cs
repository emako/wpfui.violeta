using System;
using System.Windows;

namespace Wpf.Ui.Violeta.Behaviors;

/// <summary>
/// A stateless routed event handler shared by all controls using a style.
/// </summary>
internal abstract class Behavior : EventSetter
{
    protected Behavior(RoutedEvent routedEvent, Delegate handler, bool handledEventsToo = false)
        : base(routedEvent, handler)
    {
        HandledEventsToo = handledEventsToo;
    }
}
