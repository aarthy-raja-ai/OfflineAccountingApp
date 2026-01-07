using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;

namespace OfflineAccounting.WPF.Behaviors
{
    /// <summary>
    /// Attached behavior for Popup that provides delayed close functionality.
    /// The popup stays open when mouse moves between trigger element and popup content.
    /// </summary>
    public static class PopupBehavior
    {
        private static DispatcherTimer? _closeTimer;
        private static Popup? _currentPopup;

        #region IsEnabled Attached Property
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.RegisterAttached(
                "IsEnabled",
                typeof(bool),
                typeof(PopupBehavior),
                new PropertyMetadata(false, OnIsEnabledChanged));

        public static bool GetIsEnabled(DependencyObject obj) => (bool)obj.GetValue(IsEnabledProperty);
        public static void SetIsEnabled(DependencyObject obj, bool value) => obj.SetValue(IsEnabledProperty, value);
        #endregion

        #region TriggerElement Attached Property
        public static readonly DependencyProperty TriggerElementProperty =
            DependencyProperty.RegisterAttached(
                "TriggerElement",
                typeof(UIElement),
                typeof(PopupBehavior),
                new PropertyMetadata(null));

        public static UIElement? GetTriggerElement(DependencyObject obj) => (UIElement?)obj.GetValue(TriggerElementProperty);
        public static void SetTriggerElement(DependencyObject obj, UIElement? value) => obj.SetValue(TriggerElementProperty, value);
        #endregion

        #region CloseDelay Attached Property (in milliseconds)
        public static readonly DependencyProperty CloseDelayProperty =
            DependencyProperty.RegisterAttached(
                "CloseDelay",
                typeof(int),
                typeof(PopupBehavior),
                new PropertyMetadata(300)); // Default 300ms delay

        public static int GetCloseDelay(DependencyObject obj) => (int)obj.GetValue(CloseDelayProperty);
        public static void SetCloseDelay(DependencyObject obj, int value) => obj.SetValue(CloseDelayProperty, value);
        #endregion

        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Popup popup)
            {
                if ((bool)e.NewValue)
                {
                    popup.Opened += Popup_Opened;
                    popup.Closed += Popup_Closed;
                    popup.MouseEnter += Popup_MouseEnter;
                    popup.MouseLeave += Popup_MouseLeave;
                }
                else
                {
                    popup.Opened -= Popup_Opened;
                    popup.Closed -= Popup_Closed;
                    popup.MouseEnter -= Popup_MouseEnter;
                    popup.MouseLeave -= Popup_MouseLeave;
                }
            }
        }

        private static void Popup_Opened(object sender, EventArgs e)
        {
            if (sender is Popup popup)
            {
                _currentPopup = popup;
                CancelCloseTimer();

                var trigger = GetTriggerElement(popup);
                if (trigger != null)
                {
                    trigger.MouseLeave += Trigger_MouseLeave;
                    trigger.MouseEnter += Trigger_MouseEnter;
                }
            }
        }

        private static void Popup_Closed(object sender, EventArgs e)
        {
            if (sender is Popup popup)
            {
                var trigger = GetTriggerElement(popup);
                if (trigger != null)
                {
                    trigger.MouseLeave -= Trigger_MouseLeave;
                    trigger.MouseEnter -= Trigger_MouseEnter;
                }
                
                if (_currentPopup == popup)
                {
                    _currentPopup = null;
                }
            }
        }

        private static void Popup_MouseEnter(object sender, MouseEventArgs e)
        {
            CancelCloseTimer();
        }

        private static void Popup_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is Popup popup)
            {
                StartCloseTimer(popup);
            }
        }

        private static void Trigger_MouseEnter(object sender, MouseEventArgs e)
        {
            CancelCloseTimer();
        }

        private static void Trigger_MouseLeave(object sender, MouseEventArgs e)
        {
            // Find the popup associated with this trigger
            if (_currentPopup != null && GetTriggerElement(_currentPopup) == sender)
            {
                StartCloseTimer(_currentPopup);
            }
        }

        private static void StartCloseTimer(Popup popup)
        {
            CancelCloseTimer();

            int delay = GetCloseDelay(popup);
            _closeTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(delay)
            };
            
            _closeTimer.Tick += (s, args) =>
            {
                _closeTimer?.Stop();
                popup.IsOpen = false;
            };
            
            _closeTimer.Start();
        }

        private static void CancelCloseTimer()
        {
            if (_closeTimer != null)
            {
                _closeTimer.Stop();
                _closeTimer = null;
            }
        }
    }
}
